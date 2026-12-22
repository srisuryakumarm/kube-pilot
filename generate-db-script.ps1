<#
.SYNOPSIS
    KubePilot deterministic PostgreSQL script generator for Windows / PowerShell 7+.
.DESCRIPTION
    Combines db-scripts/**/*.sql in dependency order into repository-root scripts.sql.
    Output uses UTF-8 (without BOM) and LF line endings so it matches generate-db-script.sh byte-for-byte.
.PARAMETER Check
    Verifies that scripts.sql matches current source files without modifying it.
#>
[CmdletBinding()]
param(
    [switch]$Check
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$DbScriptsDir = Join-Path $RepoRoot 'db-scripts'
$OutputFile = Join-Path $RepoRoot 'scripts.sql'

# Required execution dependency order (note: indexes run before functions/procedures).
$OrderedDirs = @(
    '00-schema',
    '10-types',
    '20-tables',
    '30-migrations',
    '60-indexes',
    '40-functions',
    '50-procedures',
    '70-seed'
)

if (-not (Test-Path -Path $DbScriptsDir -PathType Container)) {
    throw "Missing db-scripts directory: $DbScriptsDir"
}

$RequiredFiles = @(
    (Join-Path $DbScriptsDir '00-schema/pilot.schema.sql'),
    (Join-Path $DbScriptsDir '20-tables/pilot.table.sql')
)

foreach ($req in $RequiredFiles) {
    if (-not (Test-Path -Path $req -PathType Leaf)) {
        throw "Required SQL source file not found: $req"
    }
}

foreach ($dir in $OrderedDirs) {
    $sectionDir = Join-Path $DbScriptsDir $dir
    if (-not (Test-Path -Path $sectionDir -PathType Container)) {
        throw "Required subdirectory not found: $sectionDir"
    }
}

$sb = [System.Text.StringBuilder]::new()
[void]$sb.Append(
@"
-- ============================================================================
-- KubePilot Consolidated PostgreSQL Deployment Script (scripts.sql)
-- GENERATED FILE — DO NOT EDIT DIRECTLY.
-- Regenerate using: ./generate-db-script.sh (or .\generate-db-script.ps1)
-- Execute with:     psql "`$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts.sql
-- ============================================================================

SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SET check_function_bodies = false;
SET client_min_messages = warning;

"@.Replace("`r`n", "`n")
)
[void]$sb.Append("`n")

$seen = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$includedCount = 0
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

foreach ($dir in $OrderedDirs) {
    $sectionDir = Join-Path $DbScriptsDir $dir
    $files = Get-ChildItem -Path $sectionDir -Filter '*.sql' -File -Recurse |
        Where-Object { $_.Name -ne 'scripts.sql' } |
        Sort-Object -Property {
            [System.IO.Path]::GetRelativePath($RepoRoot, $_.FullName).Replace('\', '/')
        } -Culture ([System.Globalization.CultureInfo]::InvariantCulture)

    foreach ($file in $files) {
        $relPath = [System.IO.Path]::GetRelativePath($RepoRoot, $file.FullName).Replace('\', '/')
        if (-not $seen.Add($relPath)) {
            throw "Duplicate SQL source detected: $relPath"
        }

        $content = [System.IO.File]::ReadAllText($file.FullName, $utf8NoBom).Replace("`r`n", "`n").Replace("`r", "`n")

        [void]$sb.Append("`n-- ----------------------------------------------------------------------------`n")
        [void]$sb.Append("-- Source: $relPath`n")
        [void]$sb.Append("-- ----------------------------------------------------------------------------`n")
        [void]$sb.Append($content)
        [void]$sb.Append("`n")
        $includedCount++
    }
}

if ($includedCount -eq 0) {
    throw "No SQL source files discovered under $DbScriptsDir"
}

$generated = $sb.ToString()

if ($Check) {
    if (-not (Test-Path -Path $OutputFile -PathType Leaf)) {
        Write-Error "Generated file is missing: $OutputFile. Run .\generate-db-script.ps1"
        exit 1
    }
    $existing = [System.IO.File]::ReadAllText($OutputFile, $utf8NoBom)
    if ($existing -ceq $generated) {
        Write-Host "OK: scripts.sql is up to date ($includedCount source files verified)."
        exit 0
    } else {
        Write-Error "scripts.sql is out of date with db-scripts/. Run .\generate-db-script.ps1"
        exit 1
    }
} else {
    [System.IO.File]::WriteAllText($OutputFile, $generated, $utf8NoBom)
    Write-Host "Generated $OutputFile from $includedCount SQL source files."
}
