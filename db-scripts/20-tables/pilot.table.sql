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
