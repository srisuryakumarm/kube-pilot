-- SPU (Stored Procedure Update): Updates deployment lifecycle status and optional error details.

CREATE OR REPLACE PROCEDURE pilot.update_deployment_status(
    p_deployment_id  UUID,
    p_status         VARCHAR(32),
    p_ready_replicas INTEGER,
    p_error_message  VARCHAR(2000) DEFAULT NULL,
    p_completed_at   TIMESTAMPTZ DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE pilot.deployments
    SET status         = p_status,
        ready_replicas = GREATEST(COALESCE(p_ready_replicas, 0), 0),
        error_message  = p_error_message,
        completed_at   = COALESCE(p_completed_at, completed_at)
    WHERE id = p_deployment_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Deployment % does not exist.', p_deployment_id
            USING ERRCODE = 'no_data_found';
    END IF;
END;
$$;

COMMENT ON PROCEDURE pilot.update_deployment_status(UUID, VARCHAR, INTEGER, VARCHAR, TIMESTAMPTZ) IS 'Updates status, ready replica count, error message, and completion time for a deployment.';
