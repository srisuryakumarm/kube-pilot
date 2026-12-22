#!/usr/bin/env bash
set -euo pipefail

# KubePilot deterministic PostgreSQL script generator.
# Combines db-scripts/**/*.sql in dependency order into repository-root scripts.sql.
# Usage:
#   ./generate-db-script.sh          Generate/overwrite scripts.sql
#   ./generate-db-script.sh --check  Verify scripts.sql matches current source files

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$SCRIPT_DIR"
DB_SCRIPTS_DIR="$REPO_ROOT/db-scripts"
OUTPUT_FILE="$REPO_ROOT/scripts.sql"
CHECK_MODE=false

if [[ $# -gt 1 ]]; then
  echo "ERROR: Too many arguments. Usage: $0 [--check]" >&2
  exit 1
fi

if [[ $# -eq 1 ]]; then
  if [[ "$1" == "--check" ]]; then
    CHECK_MODE=true
  else
    echo "ERROR: Unknown argument '$1'. Usage: $0 [--check]" >&2
    exit 1
  fi
fi

# Required execution dependency order (note: indexes run before functions/procedures).
ORDERED_DIRS=(
  "00-schema"
  "10-types"
  "20-tables"
  "30-migrations"
  "60-indexes"
  "40-functions"
  "50-procedures"
  "70-seed"
)

if [[ ! -d "$DB_SCRIPTS_DIR" ]]; then
  echo "ERROR: Missing db-scripts directory: $DB_SCRIPTS_DIR" >&2
  exit 1
fi

REQUIRED_FILES=(
  "$DB_SCRIPTS_DIR/00-schema/pilot.schema.sql"
  "$DB_SCRIPTS_DIR/20-tables/pilot.table.sql"
)

for req in "${REQUIRED_FILES[@]}"; do
  if [[ ! -f "$req" ]]; then
    echo "ERROR: Required SQL source file not found: $req" >&2
    exit 1
  fi
done

for dir in "${ORDERED_DIRS[@]}"; do
  if [[ ! -d "$DB_SCRIPTS_DIR/$dir" ]]; then
    echo "ERROR: Required subdirectory not found: $DB_SCRIPTS_DIR/$dir" >&2
    exit 1
  fi
done

TMP_OUTPUT="$(mktemp "${TMPDIR:-/tmp}/kubepilot-scripts.XXXXXX")"
TMP_SEEN="$(mktemp "${TMPDIR:-/tmp}/kubepilot-seen.XXXXXX")"
cleanup() {
  rm -f "$TMP_OUTPUT" "$TMP_SEEN"
}
trap cleanup EXIT

{
  cat <<'HEADER'
-- ============================================================================
-- KubePilot Consolidated PostgreSQL Deployment Script (scripts.sql)
-- GENERATED FILE — DO NOT EDIT DIRECTLY.
-- Regenerate using: ./generate-db-script.sh (or .\generate-db-script.ps1)
-- Execute with:     psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts.sql
-- ============================================================================

SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SET check_function_bodies = false;
SET client_min_messages = warning;

HEADER
} > "$TMP_OUTPUT"

INCLUDED_COUNT=0

for dir in "${ORDERED_DIRS[@]}"; do
  SECTION_DIR="$DB_SCRIPTS_DIR/$dir"
  # Deterministic byte-order sort regardless of locale, recursive discovery, exclude scripts.sql.
  while IFS= read -r -d '' sql_file; do
    base_name="$(basename "$sql_file")"
    if [[ "$base_name" == "scripts.sql" ]]; then
      continue
    fi
    rel_path="${sql_file#"$REPO_ROOT"/}"
    if grep -Fxq "$rel_path" "$TMP_SEEN"; then
      echo "ERROR: Duplicate SQL source detected: $rel_path" >&2
      exit 1
    fi
    printf '%s\n' "$rel_path" >> "$TMP_SEEN"

    {
      printf '\n-- ----------------------------------------------------------------------------\n'
      printf -- '-- Source: %s\n' "$rel_path"
      printf -- '-- ----------------------------------------------------------------------------\n'
      # Normalize CRLF -> LF and guarantee trailing newline for clean concatenation.
      LC_ALL=C tr -d '\r' < "$sql_file"
      printf '\n'
    } >> "$TMP_OUTPUT"

    INCLUDED_COUNT=$((INCLUDED_COUNT + 1))
  done < <(find "$SECTION_DIR" -type f -name '*.sql' -print0 | LC_ALL=C sort -z)
done

if [[ "$INCLUDED_COUNT" -eq 0 ]]; then
  echo "ERROR: No SQL source files discovered under $DB_SCRIPTS_DIR" >&2
  exit 1
fi

if [[ "$CHECK_MODE" == true ]]; then
  if [[ ! -f "$OUTPUT_FILE" ]]; then
    echo "ERROR: Generated file is missing: $OUTPUT_FILE. Run ./generate-db-script.sh" >&2
    exit 1
  fi
  if cmp -s "$TMP_OUTPUT" "$OUTPUT_FILE"; then
    echo "OK: scripts.sql is up to date ($INCLUDED_COUNT source files verified)."
    exit 0
  else
    echo "ERROR: scripts.sql is out of date with db-scripts/. Run ./generate-db-script.sh" >&2
    diff -u "$OUTPUT_FILE" "$TMP_OUTPUT" | head -n 40 >&2 || true
    exit 1
  fi
else
  cp "$TMP_OUTPUT" "$OUTPUT_FILE"
  echo "Generated $OUTPUT_FILE from $INCLUDED_COUNT SQL source files."
fi
