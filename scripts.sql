-- ============================================================================
-- KubePilot Consolidated PostgreSQL Deployment Script (scripts.sql)
-- GENERATED FILE — DO NOT EDIT DIRECTLY.
-- Regenerate using: ./generate-db-script.sh (or .\generate-db-script.ps1)
-- Execute with:     psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f scripts.sql
-- ============================================================================

SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SET check_function_bodies = false;
SET client_min_messages = warning;


-- ----------------------------------------------------------------------------
-- Source: db-scripts/00-schema/pilot.schema.sql
-- ----------------------------------------------------------------------------
-- KubePilot canonical database schema.
-- All KubePilot database objects must reside in the pilot schema.

CREATE SCHEMA IF NOT EXISTS pilot;

COMMENT ON SCHEMA pilot IS 'KubePilot deployment and release management schema';


-- ----------------------------------------------------------------------------
-- Source: db-scripts/10-types/pilot.type.deployment_target.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/10-types/pilot.type.resource_summary.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/20-tables/pilot.table.sql
-- ----------------------------------------------------------------------------
-- KubePilot baseline table definitions (V0001 baseline).
-- Do not modify released baseline tables for future schema changes; add a versioned migration under 30-migrations/.

CREATE TABLE IF NOT EXISTS pilot.schema_migrations
(
    version     VARCHAR(32)  PRIMARY KEY,
    description VARCHAR(255) NOT NULL,
    checksum    VARCHAR(64)  NOT NULL,
    applied_at  TIMESTAMPTZ  NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC')
);

COMMENT ON TABLE pilot.schema_migrations IS 'Immutable ledger of applied versioned SQL migrations.';

CREATE TABLE IF NOT EXISTS pilot.clusters
(
    id                   UUID         PRIMARY KEY,
    name                 VARCHAR(150) NOT NULL,
    context_name         VARCHAR(200) NOT NULL,
    api_server_endpoint  VARCHAR(500) NULL,
    kubernetes_version   VARCHAR(50)  NULL,
    default_namespace    VARCHAR(63)  NOT NULL DEFAULT 'kube-pilot-dev',
    status               VARCHAR(32)  NOT NULL DEFAULT 'Unknown',
    last_health_check_at TIMESTAMPTZ  NULL,
    created_at           TIMESTAMPTZ  NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    updated_at           TIMESTAMPTZ  NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),

    CONSTRAINT uq_clusters_name UNIQUE (name),
    CONSTRAINT uq_clusters_context_name UNIQUE (context_name),
    CONSTRAINT chk_clusters_name_not_empty CHECK (BTRIM(name) <> ''),
    CONSTRAINT chk_clusters_context_not_empty CHECK (BTRIM(context_name) <> ''),
    CONSTRAINT chk_clusters_default_namespace_not_empty CHECK (BTRIM(default_namespace) <> ''),
    CONSTRAINT chk_clusters_status CHECK (status IN ('Unknown', 'Connected', 'Degraded', 'Disconnected'))
);

COMMENT ON TABLE pilot.clusters IS 'Registered Kubernetes clusters (no kubeconfig contents or credentials stored).';

CREATE TABLE IF NOT EXISTS pilot.applications
(
    id                UUID          PRIMARY KEY,
    name              VARCHAR(150)  NOT NULL,
    description       VARCHAR(1000) NULL,
    repository_url    VARCHAR(500)  NULL,
    container_image   VARCHAR(500)  NOT NULL,
    default_image_tag VARCHAR(128)  NOT NULL DEFAULT 'latest',
    container_port    INTEGER       NOT NULL DEFAULT 80,
    cluster_id        UUID          NOT NULL,
    namespace         VARCHAR(63)   NOT NULL DEFAULT 'kube-pilot-dev',
    status            VARCHAR(32)   NOT NULL DEFAULT 'Draft',
    created_at        TIMESTAMPTZ   NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    updated_at        TIMESTAMPTZ   NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),

    CONSTRAINT fk_applications_cluster FOREIGN KEY (cluster_id)
        REFERENCES pilot.clusters (id) ON DELETE RESTRICT,
    CONSTRAINT uq_applications_cluster_namespace_name UNIQUE (cluster_id, namespace, name),
    CONSTRAINT chk_applications_name_not_empty CHECK (BTRIM(name) <> ''),
    CONSTRAINT chk_applications_image_not_empty CHECK (BTRIM(container_image) <> ''),
    CONSTRAINT chk_applications_tag_not_empty CHECK (BTRIM(default_image_tag) <> ''),
    CONSTRAINT chk_applications_namespace_not_empty CHECK (BTRIM(namespace) <> ''),
    CONSTRAINT chk_applications_container_port CHECK (container_port BETWEEN 1 AND 65535),
    CONSTRAINT chk_applications_status CHECK (status IN ('Draft', 'Deploying', 'Deployed', 'Degraded', 'Failed'))
);

COMMENT ON TABLE pilot.applications IS 'Applications managed by KubePilot and targeted at a Kubernetes cluster namespace.';

CREATE TABLE IF NOT EXISTS pilot.deployments
(
    id                         UUID          PRIMARY KEY,
    application_id             UUID          NOT NULL,
    cluster_id                 UUID          NOT NULL,
    version                    VARCHAR(128)  NOT NULL,
    image                      VARCHAR(650)  NOT NULL,
    namespace                  VARCHAR(63)   NOT NULL,
    kubernetes_deployment_name VARCHAR(63)   NOT NULL,
    status                     VARCHAR(32)   NOT NULL DEFAULT 'Pending',
    error_message              VARCHAR(2000) NULL,
    requested_at               TIMESTAMPTZ   NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    completed_at               TIMESTAMPTZ   NULL,
    created_at                 TIMESTAMPTZ   NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),

    CONSTRAINT fk_deployments_application FOREIGN KEY (application_id)
        REFERENCES pilot.applications (id) ON DELETE RESTRICT,
    CONSTRAINT fk_deployments_cluster FOREIGN KEY (cluster_id)
        REFERENCES pilot.clusters (id) ON DELETE RESTRICT,
    CONSTRAINT chk_deployments_version_not_empty CHECK (BTRIM(version) <> ''),
    CONSTRAINT chk_deployments_image_not_empty CHECK (BTRIM(image) <> ''),
    CONSTRAINT chk_deployments_namespace_not_empty CHECK (BTRIM(namespace) <> ''),
    CONSTRAINT chk_deployments_k8s_name_not_empty CHECK (BTRIM(kubernetes_deployment_name) <> ''),
    CONSTRAINT chk_deployments_status CHECK (status IN ('Pending', 'InProgress', 'Succeeded', 'Failed', 'TimedOut'))
);

COMMENT ON TABLE pilot.deployments IS 'Deployment execution records persisted for KubePilot workloads.';

CREATE TABLE IF NOT EXISTS pilot.audit_events
(
    id          UUID          PRIMARY KEY,
    event_type  VARCHAR(100)  NOT NULL,
    entity_type VARCHAR(100)  NOT NULL,
    entity_id   UUID          NULL,
    description VARCHAR(2000) NOT NULL,
    created_at  TIMESTAMPTZ   NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),

    CONSTRAINT chk_audit_events_type_not_empty CHECK (BTRIM(event_type) <> ''),
    CONSTRAINT chk_audit_events_entity_type_not_empty CHECK (BTRIM(entity_type) <> ''),
    CONSTRAINT chk_audit_events_description_not_empty CHECK (BTRIM(description) <> '')
);

COMMENT ON TABLE pilot.audit_events IS 'Append-only audit trail for cluster, application, and deployment events.';


-- ----------------------------------------------------------------------------
-- Source: db-scripts/30-migrations/V0001__initial_database.sql
-- ----------------------------------------------------------------------------
-- Migration V0001: Record baseline KubePilot database schema.
-- Immutable once released. Do not edit this file after deployment.

DO $$
DECLARE
    v_version     CONSTANT VARCHAR(32)  := 'V0001';
    v_description CONSTANT VARCHAR(255) := 'Initial baseline schema (clusters, applications, deployments, audit_events, schema_migrations)';
    v_checksum    CONSTANT VARCHAR(64)  := 'd7b1e39a40c6f28a1b5c9e0f3a2d4c6e8f0a1b2c3d4e5f60718293a4b5c6d7e8';
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pilot.schema_migrations
        WHERE version = v_version
    ) THEN
        INSERT INTO pilot.schema_migrations (version, description, checksum, applied_at)
        VALUES (v_version, v_description, v_checksum, NOW() AT TIME ZONE 'UTC');
    END IF;
END
$$;


-- ----------------------------------------------------------------------------
-- Source: db-scripts/30-migrations/V0002__add_deployment_runtime_metadata.sql
-- ----------------------------------------------------------------------------
-- Migration V0002: Add runtime workload metadata columns to pilot.deployments.
-- Demonstrates additive, idempotent schema evolution recorded in pilot.schema_migrations.
-- Immutable once released. Do not edit this file after deployment.

DO $$
DECLARE
    v_version     CONSTANT VARCHAR(32)  := 'V0002';
    v_description CONSTANT VARCHAR(255) := 'Add replicas, ready_replicas, container_port, service_name, service_port, and timeout to deployments';
    v_checksum    CONSTANT VARCHAR(64)  := '8f2c4a1d9e7b3056c1d2e3f4a5b6c7d8e9f0112233445566778899aabbccddee';
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pilot.schema_migrations
        WHERE version = v_version
    ) THEN
        ALTER TABLE pilot.deployments
            ADD COLUMN IF NOT EXISTS replicas                   INTEGER     NOT NULL DEFAULT 1,
            ADD COLUMN IF NOT EXISTS ready_replicas             INTEGER     NOT NULL DEFAULT 0,
            ADD COLUMN IF NOT EXISTS container_port             INTEGER     NOT NULL DEFAULT 80,
            ADD COLUMN IF NOT EXISTS service_name               VARCHAR(63) NULL,
            ADD COLUMN IF NOT EXISTS service_port               INTEGER     NULL,
            ADD COLUMN IF NOT EXISTS deployment_timeout_seconds INTEGER     NOT NULL DEFAULT 120;

        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'chk_deployments_replicas'
              AND connamespace = 'pilot'::regnamespace
        ) THEN
            ALTER TABLE pilot.deployments
                ADD CONSTRAINT chk_deployments_replicas CHECK (replicas BETWEEN 1 AND 50);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'chk_deployments_ready_replicas'
              AND connamespace = 'pilot'::regnamespace
        ) THEN
            ALTER TABLE pilot.deployments
                ADD CONSTRAINT chk_deployments_ready_replicas CHECK (ready_replicas >= 0);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'chk_deployments_container_port'
              AND connamespace = 'pilot'::regnamespace
        ) THEN
            ALTER TABLE pilot.deployments
                ADD CONSTRAINT chk_deployments_container_port CHECK (container_port BETWEEN 1 AND 65535);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'chk_deployments_service_port'
              AND connamespace = 'pilot'::regnamespace
        ) THEN
            ALTER TABLE pilot.deployments
                ADD CONSTRAINT chk_deployments_service_port CHECK (service_port IS NULL OR service_port BETWEEN 1 AND 65535);
        END IF;

        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = 'chk_deployments_timeout_seconds'
              AND connamespace = 'pilot'::regnamespace
        ) THEN
            ALTER TABLE pilot.deployments
                ADD CONSTRAINT chk_deployments_timeout_seconds CHECK (deployment_timeout_seconds BETWEEN 10 AND 900);
        END IF;

        INSERT INTO pilot.schema_migrations (version, description, checksum, applied_at)
        VALUES (v_version, v_description, v_checksum, NOW() AT TIME ZONE 'UTC');
    END IF;
END
$$;


-- ----------------------------------------------------------------------------
-- Source: db-scripts/60-indexes/pilot.indexes.sql
-- ----------------------------------------------------------------------------
-- Non-unique performance indexes for KubePilot tables.
-- All indexes are created idempotently in the pilot schema.

CREATE INDEX IF NOT EXISTS ix_clusters_status
    ON pilot.clusters (status);

CREATE INDEX IF NOT EXISTS ix_clusters_last_health_check_at
    ON pilot.clusters (last_health_check_at DESC NULLS LAST);

CREATE INDEX IF NOT EXISTS ix_applications_cluster_id
    ON pilot.applications (cluster_id);

CREATE INDEX IF NOT EXISTS ix_applications_status
    ON pilot.applications (status);

CREATE INDEX IF NOT EXISTS ix_applications_name
    ON pilot.applications (name);

CREATE INDEX IF NOT EXISTS ix_deployments_application_id
    ON pilot.deployments (application_id);

CREATE INDEX IF NOT EXISTS ix_deployments_cluster_id
    ON pilot.deployments (cluster_id);

CREATE INDEX IF NOT EXISTS ix_deployments_status
    ON pilot.deployments (status);

CREATE INDEX IF NOT EXISTS ix_deployments_requested_at_desc
    ON pilot.deployments (requested_at DESC);

CREATE INDEX IF NOT EXISTS ix_deployments_app_requested_desc
    ON pilot.deployments (application_id, requested_at DESC);

CREATE INDEX IF NOT EXISTS ix_audit_events_entity
    ON pilot.audit_events (entity_type, entity_id);

CREATE INDEX IF NOT EXISTS ix_audit_events_event_type
    ON pilot.audit_events (event_type);

CREATE INDEX IF NOT EXISTS ix_audit_events_created_at_desc
    ON pilot.audit_events (created_at DESC);


-- ----------------------------------------------------------------------------
-- Source: db-scripts/40-functions/pilot.fn.get_cluster_overview.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/40-functions/pilot.fn.get_dashboard_summary.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/40-functions/pilot.fn.get_deployment_history.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.spc.create_deployment.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.spc.record_audit_event.sql
-- ----------------------------------------------------------------------------
-- SPC (Stored Procedure Create): Records an immutable audit event.

CREATE OR REPLACE PROCEDURE pilot.record_audit_event(
    p_id          UUID,
    p_event_type  VARCHAR(100),
    p_entity_type VARCHAR(100),
    p_entity_id   UUID,
    p_description VARCHAR(2000)
)
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO pilot.audit_events (
        id,
        event_type,
        entity_type,
        entity_id,
        description,
        created_at
    )
    VALUES (
        p_id,
        BTRIM(p_event_type),
        BTRIM(p_entity_type),
        p_entity_id,
        BTRIM(p_description),
        NOW() AT TIME ZONE 'UTC'
    );
END;
$$;

COMMENT ON PROCEDURE pilot.record_audit_event(UUID, VARCHAR, VARCHAR, UUID, VARCHAR) IS 'Inserts an audit event into pilot.audit_events.';


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.spd.purge_old_audit_events.sql
-- ----------------------------------------------------------------------------
-- SPD (Stored Procedure Delete): Retention-based audit event cleanup procedure.
-- Safe definition only: never called automatically by migrations or scripts.sql.

CREATE OR REPLACE PROCEDURE pilot.purge_old_audit_events(
    p_older_than    TIMESTAMPTZ,
    INOUT p_deleted BIGINT DEFAULT 0
)
LANGUAGE plpgsql
AS $$
BEGIN
    IF p_older_than IS NULL OR p_older_than > (NOW() AT TIME ZONE 'UTC') - INTERVAL '30 days' THEN
        RAISE EXCEPTION 'Audit retention cutoff must be at least 30 days in the past.'
            USING ERRCODE = 'invalid_parameter_value';
    END IF;

    DELETE FROM pilot.audit_events
    WHERE created_at < p_older_than;

    GET DIAGNOSTICS p_deleted = ROW_COUNT;
END;
$$;

COMMENT ON PROCEDURE pilot.purge_old_audit_events(TIMESTAMPTZ, BIGINT) IS 'Explicitly invoked retention procedure for deleting audit events older than 30+ days.';


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.sps.get_application_deployment_stats.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.spu.update_cluster_health.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/50-procedures/pilot.spu.update_deployment_status.sql
-- ----------------------------------------------------------------------------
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


-- ----------------------------------------------------------------------------
-- Source: db-scripts/70-seed/pilot.seed.sql
-- ----------------------------------------------------------------------------
-- Seed data placeholder for local development.
-- KubePilot does not insert hardcoded fake dashboard statistics, clusters, or credentials.
-- Register clusters, create applications, and run deployments through the KubePilot UI or API.

