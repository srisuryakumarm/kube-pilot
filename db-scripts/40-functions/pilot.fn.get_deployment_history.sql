-- Returns deployment history filtered optionally by application and/or cluster.

CREATE OR REPLACE FUNCTION pilot.fn_get_deployment_history(
    p_application_id UUID DEFAULT NULL,
    p_cluster_id     UUID DEFAULT NULL,
    p_limit          INTEGER DEFAULT 50
)
RETURNS TABLE (
    id                         UUID,
    application_id             UUID,
    application_name           VARCHAR(150),
    cluster_id                 UUID,
    cluster_name               VARCHAR(150),
    version                    VARCHAR(128),
    image                      VARCHAR(650),
    namespace                  VARCHAR(63),
    kubernetes_deployment_name VARCHAR(63),
    service_name               VARCHAR(63),
    replicas                   INTEGER,
    ready_replicas             INTEGER,
    container_port             INTEGER,
    status                     VARCHAR(32),
    error_message              VARCHAR(2000),
    requested_at               TIMESTAMPTZ,
    completed_at               TIMESTAMPTZ
)
LANGUAGE sql
STABLE
AS $$
    SELECT
        d.id,
        d.application_id,
        a.name AS application_name,
        d.cluster_id,
        c.name AS cluster_name,
        d.version,
        d.image,
        d.namespace,
        d.kubernetes_deployment_name,
        d.service_name,
        d.replicas,
        d.ready_replicas,
        d.container_port,
        d.status,
        d.error_message,
        d.requested_at,
        d.completed_at
    FROM pilot.deployments d
    INNER JOIN pilot.applications a ON a.id = d.application_id
    INNER JOIN pilot.clusters c ON c.id = d.cluster_id
    WHERE (p_application_id IS NULL OR d.application_id = p_application_id)
      AND (p_cluster_id IS NULL OR d.cluster_id = p_cluster_id)
    ORDER BY d.requested_at DESC
    LIMIT LEAST(GREATEST(COALESCE(p_limit, 50), 1), 200);
$$;

COMMENT ON FUNCTION pilot.fn_get_deployment_history(UUID, UUID, INTEGER) IS 'Returns filtered deployment history ordered newest first.';
