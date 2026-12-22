-- Composite type used for summarizing health/status counts across KubePilot resources.

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_type t
        INNER JOIN pg_namespace n ON n.oid = t.typnamespace
        WHERE n.nspname = 'pilot'
          AND t.typname = 'resource_summary'
    ) THEN
        CREATE TYPE pilot.resource_summary AS (
            total_count    BIGINT,
            healthy_count  BIGINT,
            degraded_count BIGINT
        );
    END IF;
END
$$;

COMMENT ON TYPE pilot.resource_summary IS 'Aggregate count summary for KubePilot resource health reporting.';
