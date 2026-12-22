#!/usr/bin/env bash
set -euo pipefail

# Safely executes repository-root scripts.sql against the configured PostgreSQL database.
# Never runs against an unidentified database URL and validates scripts.sql freshness first.

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
SQL_FILE="$REPO_ROOT/scripts.sql"
ENV_FILE="$REPO_ROOT/.env"

# Load .env values only when not already exported in the caller's environment.
if [[ -f "$ENV_FILE" ]]; then
  while IFS= read -r line || [[ -n "$line" ]]; do
    [[ -z "$line" || "$line" =~ ^[[:space:]]*# ]] && continue
    key="${line%%=*}"
    val="${line#*=}"
    if [[ -z "${!key+x}" ]]; then
      export "$key=$val"
    fi
  done < "$ENV_FILE"
fi

if [[ -z "${DATABASE_URL:-}" ]]; then
  echo "ERROR: DATABASE_URL is not set. Export DATABASE_URL or configure it in .env." >&2
  exit 1
fi

if [[ "$DATABASE_URL" == *"CHANGE_ME"* ]]; then
  echo "ERROR: DATABASE_URL contains placeholder password text ('CHANGE_ME'). Update .env first." >&2
  exit 1
fi

if ! command -v psql >/dev/null 2>&1; then
  echo "ERROR: psql CLI is not installed or not on PATH." >&2
  exit 1
fi

"$REPO_ROOT/generate-db-script.sh" --check

if [[ ! -f "$SQL_FILE" ]]; then
  echo "ERROR: Missing SQL file: $SQL_FILE" >&2
  exit 1
fi

# Redact credentials before logging target database details.
REDACTED_URL="$(python3 -c '
import os, urllib.parse
u = urllib.parse.urlparse(os.environ["DATABASE_URL"])
host = u.hostname or "unknown"
port = f":{u.port}" if u.port else ""
db = u.path.lstrip("/") or "unknown"
user = u.username or "unknown"
print(f"{u.scheme}://{user}:***@{host}{port}/{db}")
')"

echo "Applying $SQL_FILE to $REDACTED_URL ..."
psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f "$SQL_FILE"
echo "Successfully applied scripts.sql."
