-- =====================================================================
-- Menú lateral dinámico. parent_menu_id anida opciones; icon es el @case de
-- shared/components/icon/icon.html en el frontend.
-- =====================================================================
INSERT INTO menu (name, translation_key, route, icon, parent_menu_id, display_order, is_active, permission_id) VALUES
('Inicio', 'nav.home', '/', 'home', NULL, 1, TRUE, NULL),
('Reportes Diarios', 'nav.dailyReports', '/daily-reports', 'report', NULL, 2, TRUE, NULL),
('Cuenta Individual', 'nav.accounts', '/accounts', 'cash', NULL, 3, TRUE, NULL),
('Ranking por Equipos', 'nav.ranking', '/ranking', 'trophy', NULL, 4, TRUE, NULL),
('Tienda', 'nav.store', NULL, 'gift', NULL, 5, TRUE, NULL),
('Configuración', 'nav.settings', NULL, 'settings', NULL, 6, TRUE, NULL),
('Administración', 'nav.admin', NULL, 'admin', NULL, 7, TRUE, NULL)
ON CONFLICT DO NOTHING;

INSERT INTO menu (name, translation_key, route, icon, parent_menu_id, display_order, is_active, permission_id)
SELECT v.name, v.key, v.route, NULL, m.menu_id, v.ord, TRUE, NULL
FROM (VALUES
    ('Tienda', 'Canjes', 'nav.redemptions', '/redemptions', 1),
    ('Tienda', 'Premios', 'nav.prizes', '/catalogs/prizes', 2),
    ('Configuración', 'Campañas', 'nav.campaigns', '/catalogs/campaigns', 1),
    ('Configuración', 'Equipos', 'nav.teams', '/catalogs/teams', 2),
    ('Configuración', 'Colportores', 'nav.canvassers', '/catalogs/canvassers', 3),
    ('Administración', 'Usuarios', 'nav.users', '/admin/users', 1),
    ('Administración', 'Roles', 'nav.roles', '/admin/roles', 2),
    ('Administración', 'Permisos', 'nav.permissions', '/admin/permissions', 3)
) AS v(parent, name, key, route, ord)
JOIN menu m ON m.name = v.parent AND m.parent_menu_id IS NULL
ON CONFLICT DO NOTHING;
