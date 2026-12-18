-- =====================================================================
-- Migración 2026-12-18: un equipo puede tener varios líderes.
-- Reemplaza team.leader_user_id por la tabla team_leader, copiando los líderes actuales.
-- Idempotente: se puede correr más de una vez.
-- =====================================================================
BEGIN;

CREATE TABLE IF NOT EXISTS team_leader (
    team_id BIGINT NOT NULL,
    app_user_id BIGINT NOT NULL,
    CONSTRAINT pk_team_leader PRIMARY KEY (team_id, app_user_id),
    CONSTRAINT fk_team_leader_team FOREIGN KEY (team_id) REFERENCES team(team_id) ON DELETE CASCADE,
    CONSTRAINT fk_team_leader_user FOREIGN KEY (app_user_id) REFERENCES app_user(app_user_id)
);
CREATE INDEX IF NOT EXISTS idx_team_leader_user ON team_leader(app_user_id);

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'team' AND column_name = 'leader_user_id') THEN
        INSERT INTO team_leader (team_id, app_user_id)
        SELECT team_id, leader_user_id FROM team WHERE leader_user_id IS NOT NULL
        ON CONFLICT DO NOTHING;
        ALTER TABLE team DROP COLUMN leader_user_id;
    END IF;
END $$;

COMMIT;
