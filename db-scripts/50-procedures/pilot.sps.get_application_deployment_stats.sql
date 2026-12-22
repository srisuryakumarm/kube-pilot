-- SPS (Stored Procedure Select): Implemented as a PostgreSQL RETURNS TABLE function.
-- PostgreSQL PROCEDURE objects cannot directly return row sets like SQL Server SELECT procedures.
-- Functions returning TABLE(...) are the idiomatic PostgreSQL equivalent for selectable routines.

CREATE OR REPLACE FUNCTION pilot.sps_get_application_deployment_stats(
    p_application_id UUID
)
RETURNS TABLE (
    application_id     UUID,
    total_deployments  BIGINT,
    succeeded_count    BIGINT,
    failed_count       BIGINT,
    last_requested_at  TIMESTAMPTZ
)
LANGUAGE sql
STABLE
AS $$
    SELECT
        p_application_id AS application_id,
        COUNT(*) AS total_deployments,
        COUNT(*) FILTER (WHERE status = 'Succeeded') AS succeeded_count,
        COUNT(*) FILTER (WHERE status IN ('Failed', 'TimedOut')) AS failed_count,
        MAX(requested_at) AS last_requested_at
    FROM pilot.deployments
    WHERE application_id = p_application_id;
$$;

COMMENT ON FUNCTION pilot.sps_get_application_deployment_stats(UUID) IS 'Returns deployment summary statistics for a single application.';
