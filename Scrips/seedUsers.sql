-- =====================================================================
-- Usuarios de prueba (cambiar las contraseñas en producción).
--   mbos   -> mbos123   (M-BOS)
--   admin  -> admin123  (Administrador)
--   lider  -> lider123  (Lider de Equipo; seedCampaign.sql lo asigna a Pathfinders)
-- =====================================================================
INSERT INTO app_user (first_name, last_name, email, username, password_hash, is_active) VALUES
('M-BOS', 'Superusuario', 'mbos@colporcash.local', 'mbos', '$2a$11$fsBqZERjTNAiKE.bqJ5/KeN4p54bE2VbE1ctTAeX8eUgf715PzWGq', TRUE),
('Administrador', 'ColporCash', 'admin@colporcash.local', 'admin', '$2a$11$utQHUggnJrfWUyZYm4dyKeDKnpyAth998PyZL0D1XXVTuIfQ4wv.O', TRUE),
('Líder', 'Pathfinders', 'lider@colporcash.local', 'lider', '$2a$11$Q0zDMlU1fu6.FJ0IdO7pO.OCd9NGpFsFXvZPVmnce93PmxWMR2/mK', TRUE)
ON CONFLICT (username) DO NOTHING;

INSERT INTO app_user_role (app_user_id, role_id)
SELECT u.app_user_id, r.role_id
FROM app_user u
JOIN role r ON (u.username, r.name) IN (('mbos', 'M-BOS'), ('admin', 'Administrador'), ('lider', 'Lider de Equipo'))
ON CONFLICT (app_user_id, role_id) DO NOTHING;
