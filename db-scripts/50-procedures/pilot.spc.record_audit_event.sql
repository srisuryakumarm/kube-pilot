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
