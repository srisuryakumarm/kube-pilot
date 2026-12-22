-- SPC (Stored Procedure Create): Creates a deployment record and associated audit event.

CREATE OR REPLACE PROCEDURE pilot.create_deployment(
    p_id                         UUID,
    p_application_id             UUID,
    p_cluster_id                 UUID,
    p_version                    VARCHAR(128),
    p_image                      VARCHAR(650),
    p_namespace                  VARCHAR(63),
    p_kubernetes_deployment_name VARCHAR(63),
    p_replicas                   INTEGER DEFAULT 1,
    p_container_port             INTEGER DEFAULT 80,
    p_service_name               VARCHAR(63) DEFAULT NULL,
    p_service_port               INTEGER DEFAULT NULL,
    p_timeout_seconds            INTEGER DEFAULT 120,
    p_audit_event_id             UUID DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
DECLARE
    v_now TIMESTAMPTZ := NOW() AT TIME ZONE 'UTC';
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pilot.applications WHERE id = p_application_id) THEN
        RAISE EXCEPTION 'Application % does not exist.', p_application_id
            USING ERRCODE = 'foreign_key_violation';
    END IF;

    IF NOT EXISTS (SELECT 1 FROM pilot.clusters WHERE id = p_cluster_id) THEN
        RAISE EXCEPTION 'Cluster % does not exist.', p_cluster_id
            USING ERRCODE = 'foreign_key_violation';
    END IF;

    INSERT INTO pilot.deployments (
        id,
        application_id,
        cluster_id,
        version,
        image,
        namespace,
        kubernetes_deployment_name,
        status,
        replicas,
        ready_replicas,
        container_port,
        service_name,
        service_port,
        deployment_timeout_seconds,
        requested_at,
        created_at
    )
    VALUES (
        p_id,
        p_application_id,
        p_cluster_id,
        BTRIM(p_version),
        BTRIM(p_image),
        BTRIM(p_namespace),
        BTRIM(p_kubernetes_deployment_name),
        'Pending',
        p_replicas,
        0,
        p_container_port,
        p_service_name,
        p_service_port,
        p_timeout_seconds,
        v_now,
        v_now
    );

    IF p_audit_event_id IS NOT NULL THEN
        CALL pilot.record_audit_event(
            p_audit_event_id,
            'DeploymentRequested',
            'Deployment',
            p_id,
            FORMAT('Requested deployment %s (%s) to namespace %s.', p_kubernetes_deployment_name, p_image, p_namespace)
        );
    END IF;
END;
$$;

COMMENT ON PROCEDURE pilot.create_deployment IS 'Creates a pending deployment record and optional audit event.';
