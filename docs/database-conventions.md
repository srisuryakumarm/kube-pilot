# Database Conventions and Script Management

All KubePilot database objects reside in PostgreSQL database **`kubepilot`** under a single dedicated schema: **`pilot`**. Project objects are never created in the `public` schema.

Versioned SQL scripts under `db-scripts/` are the **sole canonical source of truth** for schema evolution. EF Core migrations and `Database.EnsureCreated()` are intentionally not used.

---

## 1. Naming Standards

| Object Kind | Folder | File Naming Pattern | SQL Object Pattern | Example |
| --- | --- | --- | --- | --- |
| Schema | `db-scripts/00-schema/` | `pilot.schema.sql` | `pilot` | `pilot.schema.sql` |
| User-defined type | `db-scripts/10-types/` | `pilot.type.<name>.sql` | `pilot.<snake_name>` | `pilot.type.deployment_target.sql` |
| Baseline tables | `db-scripts/20-tables/` | `pilot.table.sql` | `pilot.<plural_snake_name>` | `pilot.table.sql` |
| Versioned migration | `db-scripts/30-migrations/` | `V<0000>__<description>.sql` | Ledger row in `pilot.schema_migrations` | `V0002__add_deployment_runtime_metadata.sql` |
| Function | `db-scripts/40-functions/` | `pilot.fn.<name>.sql` | `pilot.fn_<name>` | `pilot.fn.get_dashboard_summary.sql` |
| Stored procedure (Create) | `db-scripts/50-procedures/` | `pilot.spc.<name>.sql` | `pilot.<name>` | `pilot.spc.create_deployment.sql` |
| Stored procedure (Update) | `db-scripts/50-procedures/` | `pilot.spu.<name>.sql` | `pilot.<name>` | `pilot.spu.update_deployment_status.sql` |
| Stored procedure (Delete) | `db-scripts/50-procedures/` | `pilot.spd.<name>.sql` | `pilot.<name>` | `pilot.spd.purge_old_audit_events.sql` |
| Stored procedure (Select) | `db-scripts/50-procedures/` | `pilot.sps.<name>.sql` | `pilot.sps_<name>` (function returning `TABLE`) | `pilot.sps.get_application_deployment_stats.sql` |
| Indexes | `db-scripts/60-indexes/` | `pilot.indexes.sql` | `ix_<table>_<cols>` / `uq_<table>_<cols>` | `pilot.indexes.sql` |
| Seed data | `db-scripts/70-seed/` | `pilot.seed.sql` | Idempotent inserts only | `pilot.seed.sql` |

### Constraint Naming

- Primary keys: `<table_name>_pkey` (default PostgreSQL convention)
- Foreign keys: `fk_<table>_<referenced_entity>` (e.g., `fk_applications_cluster`)
- Unique constraints: `uq_<table>_<columns>` (e.g., `uq_clusters_context_name`)
- Check constraints: `chk_<table>_<rule>` (e.g., `chk_clusters_status`)
- Non-unique indexes: `ix_<table>_<columns>` (e.g., `ix_deployments_requested_at_desc`)

---

## 2. PostgreSQL-Specific Syntax Notes

Do not copy SQL Server syntax into PostgreSQL scripts.

- Use `CREATE OR REPLACE PROCEDURE` and `CREATE OR REPLACE FUNCTION` (never `CREATE OR ALTER`).
- **Selectable routines (`sps`)**: PostgreSQL `PROCEDURE` objects cannot directly return row sets like SQL Server `SELECT` procedures. Implement `pilot.sps.*` routines as `CREATE OR REPLACE FUNCTION ... RETURNS TABLE (...) LANGUAGE sql STABLE`.
- **User-defined types**: PostgreSQL does not have SQL Server user-defined table types (TVPs). Use **composite types** (`CREATE TYPE pilot.<name> AS (...)`), arrays of composite types, or `RETURNS TABLE` functions.
- **Status columns**: Prefer `VARCHAR` + `CHECK` constraints over PostgreSQL `ENUM` types so adding future statuses via migrations stays fully transactional and painless.
- **Timestamps**: Always use `TIMESTAMPTZ` storing UTC values.

---

## 3. Idempotency Standards

Every script must be safe to run repeatedly (`psql -v ON_ERROR_STOP=1 -f scripts.sql`) with zero errors and zero unintended data mutations.

- Schema: `CREATE SCHEMA IF NOT EXISTS pilot;`
- Table: `CREATE TABLE IF NOT EXISTS pilot.<name> (...);`
- Index: `CREATE INDEX IF NOT EXISTS ix_... ON pilot.<table> (...);`
- Functions & Procedures: `CREATE OR REPLACE FUNCTION` / `CREATE OR REPLACE PROCEDURE`
- Composite Types: guarded with a `DO $$` check against `pg_type` + `pg_namespace`
- Migrations: guarded with `IF NOT EXISTS (SELECT 1 FROM pilot.schema_migrations WHERE version = 'Vxxxx')`

---

## 4. Migration Versioning & Immutability

`pilot.schema_migrations` records:

- `version` (`VARCHAR(32) PRIMARY KEY`) — sequential tag like `V0001`, `V0002`, `V0003`
- `description` (`VARCHAR(255)`) — human-readable summary
- `checksum` (`VARCHAR(64)`) — SHA-256 hex digest identifying the migration
- `applied_at` (`TIMESTAMPTZ`) — UTC timestamp when applied

Rules:

1. **Once released, never edit a migration file or baseline `pilot.table.sql`.**
2. Create a new sequential file under `db-scripts/30-migrations/`.
3. Check `pilot.schema_migrations` before applying changes; insert the ledger row only inside the guarded block.
4. Never use destructive `DROP TABLE`, `DROP SCHEMA`, or `TRUNCATE` in normal upgrade migrations. If a destructive change is ever required, document it and plan a staged transition.

---

## 5. Current Database Objects

### Tables (`pilot`)

- `pilot.schema_migrations` — migration ledger (`V0001`, `V0002`)
- `pilot.clusters` — registered Kubernetes clusters (no kubeconfig/credentials)
- `pilot.applications` — application definitions and image defaults
- `pilot.deployments` — deployment execution records (extended by `V0002` with `replicas`, `ready_replicas`, `container_port`, `service_name`, `service_port`, `deployment_timeout_seconds`)
- `pilot.audit_events` — append-only operational audit trail

### Composite Types (`pilot`)

- `pilot.deployment_target`
- `pilot.resource_summary`

### Functions & Procedures (`pilot`)

- `pilot.fn_get_dashboard_summary()`
- `pilot.fn_get_cluster_overview()`
- `pilot.fn_get_deployment_history(p_application_id, p_cluster_id, p_limit)`
- `pilot.sps_get_application_deployment_stats(p_application_id)`
- `pilot.create_deployment(...)` (`spc`)
- `pilot.record_audit_event(...)` (`spc`)
- `pilot.update_deployment_status(...)` (`spu`)
- `pilot.update_cluster_health(...)` (`spu`)
- `pilot.purge_old_audit_events(p_older_than, INOUT p_deleted)` (`spd`, definition only; requires cutoff >= 30 days ago)

---

## 6. Generating and Applying `scripts.sql`

### Deterministic Dependency Order

Both `generate-db-script.sh` and `generate-db-script.ps1` assemble `scripts.sql` in exact order:

1. `00-schema`
2. `10-types`
3. `20-tables`
4. `30-migrations`
5. `60-indexes` *(intentionally before functions and procedures)*
6. `40-functions`
7. `50-procedures`
8. `70-seed`

Within each directory, files are discovered recursively, sorted deterministically (`LC_ALL=C` / invariant ordinal), normalized to LF line endings, UTF-8 encoded without BOM, and wrapped with source-file header comments. Both scripts produce **byte-for-byte identical output**.

### Commands

```bash
# Generate scripts.sql (macOS / Linux)
./generate-db-script.sh

# Verify scripts.sql matches db-scripts/ without modifying (CI check)
./generate-db-script.sh --check

# Apply scripts.sql safely to DATABASE_URL from env or .env
./scripts/apply-db-script.sh
```

Equivalent PowerShell 7+ commands (Windows / cross-platform):

```powershell
.\generate-db-script.ps1
.\generate-db-script.ps1 -Check
.\scripts\apply-db-script.ps1
```

---

## 7. Common Schema Recipes

### How to Add a New Column

Create `db-scripts/30-migrations/V0003__add_cluster_region.sql`:

```sql
DO $$
DECLARE
    v_version     CONSTANT VARCHAR(32)  := 'V0003';
    v_description CONSTANT VARCHAR(255) := 'Add optional region column to pilot.clusters';
    v_checksum    CONSTANT VARCHAR(64)  := '<sha256-of-migration-spec>';
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pilot.schema_migrations WHERE version = v_version) THEN
        ALTER TABLE pilot.clusters
            ADD COLUMN IF NOT EXISTS region VARCHAR(64) NULL;

        INSERT INTO pilot.schema_migrations (version, description, checksum, applied_at)
        VALUES (v_version, v_description, v_checksum, NOW() AT TIME ZONE 'UTC');
    END IF;
END
$$;
```

Then update the corresponding EF Core entity/configuration, regenerate `scripts.sql`, run `--check`, and apply.

### How to Add a New Table

Add a versioned migration (e.g., `V0004__add_deployment_labels.sql`) creating the table with `CREATE TABLE IF NOT EXISTS pilot.deployment_labels (...)`, explicit constraints, and a `pilot.schema_migrations` ledger entry. Do **not** modify `pilot.table.sql` after initial release.

### How to Add a Procedure or Function

- Add `db-scripts/50-procedures/pilot.spu.<name>.sql` using `CREATE OR REPLACE PROCEDURE pilot.<name>(...)`.
- Or add `db-scripts/40-functions/pilot.fn.<name>.sql` using `CREATE OR REPLACE FUNCTION pilot.fn_<name>(...) RETURNS TABLE(...)`.
- Regenerate `scripts.sql` and verify with `./generate-db-script.sh --check`.

---

## 8. Backup Considerations

- Back up the `kubepilot` database regularly with `pg_dump --format=custom --schema=pilot "$DATABASE_URL" > kubepilot-pilot-$(date +%Y%m%d).dump`.
- Match `pg_dump` major version to PostgreSQL server major version (PostgreSQL 18).
- Test restores into an isolated database before relying on backups.
- Docker Compose persists data in named volume `kubepilot-pgdata` mounted at `/var/lib/postgresql` (PostgreSQL 18+ image convention). Never delete this volume unless you intend to wipe local development data.
