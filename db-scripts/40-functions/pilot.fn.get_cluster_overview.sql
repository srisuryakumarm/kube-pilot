-- Returns registered clusters with derived application and deployment counts.

CREATE OR REPLACE FUNCTION pilot.fn_get_cluster_overview()
RETURNS TABLE (
    id                   UUID,
    name                 VARCHAR(150),
    context_name         VARCHAR(200),
    api_server_endpoint  VARCHAR(500),
    kubernetes_version   VARCHAR(50),
    default_namespace    VARCHAR(63),
    status               VARCHAR(32),
    last_health_check_at TIMESTAMPTZ,
    application_count    BIGINT,
    deployment_count     BIGINT,
    failed_count         BIGINT
)
LANGUAGE sql
STABLE
AS $$
    SELECT
        c.id,
        c.name,
        c.context_name,
        c.api_server_endpoint,
        c.kubernetes_version,
        c.default_namespace,
        c.status,
        c.last_health_check_at,
        COUNT(DISTINCT a.id) AS application_count,
        COUNT(DISTINCT d.id) AS deployment_count,
        COUNT(DISTINCT d.id) FILTER (WHERE d.status IN ('Failed', 'TimedOut')) AS failed_count
    FROM pilot.clusters c
    LEFT JOIN pilot.applications a ON a.cluster_id = c.id
    LEFT JOIN pilot.deployments d ON d.cluster_id = c.id
    GROUP BY
        c.id, c.name, c.context_name, c.api_server_endpoint,
        c.kubernetes_version, c.default_namespace, c.status, c.last_health_check_at
    ORDER BY c.name ASC;
$$;

COMMENT ON FUNCTION pilot.fn_get_cluster_overview() IS 'Returns clusters along with application and deployment counts.';
