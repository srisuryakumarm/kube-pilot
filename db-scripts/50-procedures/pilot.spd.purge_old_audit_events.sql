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
