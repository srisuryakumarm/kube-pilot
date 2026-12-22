-- KubePilot canonical database schema.
-- All KubePilot database objects must reside in the pilot schema.

CREATE SCHEMA IF NOT EXISTS pilot;

COMMENT ON SCHEMA pilot IS 'KubePilot deployment and release management schema';
