-- =====================================================================
-- Roles de ColporCash. Requiere seedPermissions.sql.
--   M-BOS            : superusuario.
--   Administrador    : configura campañas, equipos, colportores, premios y registra canjes.
--   Lider de Equipo  : registra los reportes diarios y colportores de SU equipo
--                      (team.leader_user_id) y ve el ranking.
-- Los nombres deben coincidir con CanvasserCash.Application/Services/AppRoles.cs.
-- =====================================================================
INSERT INTO role (name, description, is_active) VALUES
('M-BOS', 'Superusuario', TRUE),
('Administrador', 'Configura campañas, equipos, colportores y premios; registra canjes; ve todo', TRUE),
('Lider de Equipo', 'Registra los reportes diarios de su equipo y ve el ranking', TRUE)
ON CONFLICT DO NOTHING;

INSERT INTO role_permission (role_id, permission_id, created_at)
SELECT r.role_id, p.permission_id, NOW()
FROM role r CROSS JOIN permission p
WHERE r.name IN ('M-BOS', 'Administrador', 'Lider de Equipo') AND p.code = 'trabajo'
ON CONFLICT (role_id, permission_id) DO NOTHING;
