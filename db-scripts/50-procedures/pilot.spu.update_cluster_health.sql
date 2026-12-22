-- SPU (Stored Procedure Update): Updates cluster connectivity status and observed Kubernetes version.

CREATE OR REPLACE PROCEDURE pilot.update_cluster_health(
    p_cluster_id         UUID,
    p_status             VARCHAR(32),
    p_kubernetes_version VARCHAR(50),
    p_checked_at         TIMESTAMPTZ
)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE pilot.clusters
    SET status               = p_status,
        kubernetes_version   = COALESCE(p_kubernetes_version, kubernetes_version),
        last_health_check_at = p_checked_at,
        updated_at           = NOW() AT TIME ZONE 'UTC'
    WHERE id = p_cluster_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Cluster % does not exist.', p_cluster_id
            USING ERRCODE = 'no_data_found';
    END IF;
END;
$$;

COMMENT ON PROCEDURE pilot.update_cluster_health(UUID, VARCHAR, VARCHAR, TIMESTAMPTZ) IS 'Persists cluster connectivity status and detected Kubernetes version.';
