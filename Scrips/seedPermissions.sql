-- =====================================================================
-- Permisos: igual que CheckInvoice, solo dos códigos asignables.
--   - "visita" : solo lectura, cumple cualquier [Authorize(Policy="x.view")].
--   - "trabajo": acceso completo, cumple todas las políticas.
-- Ver CanvasserCash.Infrastructure/Authorization/PermissionAuthorizationHandler.cs
-- Lo que es solo del Administrador (campañas, equipos, premios, canjes) además
-- exige el rol con [Authorize(Roles = AppRoles.Admins)].
-- =====================================================================
INSERT INTO permission (code, name, description, module) VALUES
('visita', 'Visita (solo ver)', 'Puede ver todo el sistema, pero no crear, editar ni eliminar nada.', 'General'),
('trabajo', 'Trabajo (acceso completo)', 'Acceso completo: puede ver, crear, editar y eliminar según su rol.', 'General')
ON CONFLICT (code) DO NOTHING;
