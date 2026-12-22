-- Returns aggregate dashboard metrics computed directly from persisted records in the pilot schema.

CREATE OR REPLACE FUNCTION pilot.fn_get_dashboard_summary()
RETURNS TABLE (
    total_clusters      BIGINT,
    connected_clusters  BIGINT,
    total_applications  BIGINT,
    active_deployments  BIGINT,
    failed_deployments  BIGINT
)
LANGUAGE sql
STABLE
AS $$
    SELECT
        (SELECT COUNT(*) FROM pilot.clusters) AS total_clusters,
        (SELECT COUNT(*) FROM pilot.clusters WHERE status = 'Connected') AS connected_clusters,
        (SELECT COUNT(*) FROM pilot.applications) AS total_applications,
        (SELECT COUNT(*) FROM pilot.deployments WHERE status IN ('Pending', 'InProgress', 'Succeeded')) AS active_deployments,
        (SELECT COUNT(*) FROM pilot.deployments WHERE status IN ('Failed', 'TimedOut')) AS failed_deployments;
$$;

COMMENT ON FUNCTION pilot.fn_get_dashboard_summary() IS 'Returns aggregate KubePilot dashboard counts.';
