-- =====================================================================
-- Qué opciones del menú ve cada rol. Un grupo (Tienda, Configuración,
-- Administración) se oculta solo si no tiene hijos visibles.
-- =====================================================================

-- M-BOS y Administrador: todo.
INSERT INTO menu_role (menu_id, role_id)
SELECT m.menu_id, r.role_id
FROM menu m, role r
WHERE r.name IN ('M-BOS', 'Administrador')
ON CONFLICT DO NOTHING;

-- Líder de Equipo: inicio, reportes diarios, cuenta individual (de su equipo), ranking
-- y colportores (para registrar a los de su equipo).
INSERT INTO menu_role (menu_id, role_id)
SELECT m.menu_id, r.role_id
FROM menu m, role r
WHERE r.name = 'Lider de Equipo'
  AND (m.route IN ('/', '/daily-reports', '/accounts', '/ranking', '/catalogs/canvassers')
       OR m.name = 'Configuración')
ON CONFLICT DO NOTHING;
