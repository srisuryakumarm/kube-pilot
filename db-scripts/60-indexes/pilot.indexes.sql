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
