<#
.SYNOPSIS
    Safely executes repository-root scripts.sql against the configured PostgreSQL database.
.DESCRIPTION
    Validates DATABASE_URL, confirms scripts.sql is up to date with db-scripts/, and runs psql
    with ON_ERROR_STOP=1.
#>
[CmdletBinding()]
param(
    [string]$DatabaseUrl = $env:DATABASE_URL
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = Split-Path -Parent $ScriptDir
$SqlFile = Join-Path $RepoRoot 'scripts.sql'
$EnvFile = Join-Path $RepoRoot '.env'

if ([string]::IsNullOrWhiteSpace($DatabaseUrl) -and (Test-Path -Path $EnvFile -PathType Leaf)) {
    foreach ($line in [System.IO.File]::ReadAllLines($EnvFile)) {
        if ([string]::IsNullOrWhiteSpace($line) -or $line.TrimStart().StartsWith('#')) {
            continue
        }
        $idx = $line.IndexOf('=')
        if ($idx -gt 0) {
            $key = $line.Substring(0, $idx).Trim()
            $val = $line.Substring($idx + 1)
            if ($key -eq 'DATABASE_URL' -and [string]::IsNullOrWhiteSpace($DatabaseUrl)) {
                $DatabaseUrl = $val
            }
        }
    }
}

if ([string]::IsNullOrWhiteSpace($DatabaseUrl)) {
    throw "DATABASE_URL is not set. Export DATABASE_URL, pass -DatabaseUrl, or configure .env."
}

if ($DatabaseUrl.Contains('CHANGE_ME')) {
    throw "DATABASE_URL contains placeholder password text ('CHANGE_ME'). Update .env first."
}

if (-not (Get-Command psql -ErrorAction SilentlyContinue)) {
    throw "psql CLI is not installed or not on PATH."
}

& (Join-Path $RepoRoot 'generate-db-script.ps1') -Check
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$uri = [System.Uri]$DatabaseUrl
$redacted = "{0}://{1}:***@{2}:{3}{4}" -f $uri.Scheme, ($uri.UserInfo.Split(':')[0]), $uri.Host, $uri.Port, $uri.AbsolutePath
Write-Host "Applying $SqlFile to $redacted ..."

& psql $DatabaseUrl -v ON_ERROR_STOP=1 -f $SqlFile
if ($LASTEXITCODE -ne 0) {
    throw "psql failed with exit code $LASTEXITCODE"
}

Write-Host "Successfully applied scripts.sql."
