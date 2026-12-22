-- Composite type representing a Kubernetes deployment target specification.
-- PostgreSQL uses composite types (and arrays of composite types) rather than SQL Server table types.

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_type t
        INNER JOIN pg_namespace n ON n.oid = t.typnamespace
        WHERE n.nspname = 'pilot'
          AND t.typname = 'deployment_target'
    ) THEN
        CREATE TYPE pilot.deployment_target AS (
            cluster_id       UUID,
            namespace_name   VARCHAR(63),
            image_repository VARCHAR(500),
            image_tag        VARCHAR(128),
            replicas         INTEGER,
            container_port   INTEGER
        );
    END IF;
END
$$;

COMMENT ON TYPE pilot.deployment_target IS 'Composite specification describing a target Kubernetes deployment.';
