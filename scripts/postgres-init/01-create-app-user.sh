#!/usr/bin/env bash
set -euo pipefail

# Runs once when the PostgreSQL container initializes a brand-new data directory.
# Creates the pilot schema (owned by admin) and a least-privilege application role.

APP_USER="${POSTGRES_APP_USER:-kubepilot_app}"
APP_PASSWORD="${POSTGRES_APP_PASSWORD:-}"

if [[ -z "$APP_PASSWORD" ]]; then
  echo "ERROR: POSTGRES_APP_PASSWORD must be provided." >&2
  exit 1
fi

psql -v ON_ERROR_STOP=1 \
  --username "$POSTGRES_USER" \
  --dbname "$POSTGRES_DB" \
  -v db_name="$POSTGRES_DB" \
  -v app_user="$APP_USER" \
  -v app_password="$APP_PASSWORD" <<'EOSQL'
CREATE SCHEMA IF NOT EXISTS pilot;

SELECT format('CREATE ROLE %I LOGIN PASSWORD %L NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT', :'app_user', :'app_password')
WHERE NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = :'app_user')\gexec

REVOKE ALL ON SCHEMA public FROM PUBLIC;
REVOKE CREATE ON SCHEMA public FROM :"app_user";

GRANT CONNECT ON DATABASE :"db_name" TO :"app_user";
GRANT USAGE ON SCHEMA pilot TO :"app_user";
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA pilot TO :"app_user";
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA pilot TO :"app_user";
GRANT EXECUTE ON ALL ROUTINES IN SCHEMA pilot TO :"app_user";

ALTER DEFAULT PRIVILEGES IN SCHEMA pilot
    GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO :"app_user";
ALTER DEFAULT PRIVILEGES IN SCHEMA pilot
    GRANT USAGE, SELECT ON SEQUENCES TO :"app_user";
ALTER DEFAULT PRIVILEGES IN SCHEMA pilot
    GRANT EXECUTE ON ROUTINES TO :"app_user";
EOSQL
