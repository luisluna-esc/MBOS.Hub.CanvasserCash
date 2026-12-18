-- =====================================================================
-- Campaña inicial con la hoja "Configuracion" del Excel COLPORCASH MBOS.xlsx:
--   1 hora = 1, 1 presentación = 2, 1 libro = 5, bono extra = 10
--   Equipos: Pathfinders, Centinelas, Gedeones
-- =====================================================================
INSERT INTO campaign (name, start_date, end_date, hour_value, presentation_value, book_value, bonus_value, bonus_goal, is_active)
SELECT 'Campaña 2026', DATE '2026-12-01', NULL, 1, 2, 5, 10, '30 Presentaciones/10 horas de trabajo', TRUE
WHERE NOT EXISTS (SELECT 1 FROM campaign WHERE name = 'Campaña 2026');

INSERT INTO team (campaign_id, name, is_active)
SELECT c.campaign_id, t.name, TRUE
FROM campaign c
CROSS JOIN (VALUES ('Pathfinders'), ('Centinelas'), ('Gedeones')) AS t(name)
WHERE c.name = 'Campaña 2026'
ON CONFLICT (campaign_id, name) DO NOTHING;

-- Usuario de prueba "lider" como líder de Pathfinders (solo si existe: en producción no se crea).
INSERT INTO team_leader (team_id, app_user_id)
SELECT t.team_id, u.app_user_id
FROM team t
JOIN campaign c ON c.campaign_id = t.campaign_id AND c.name = 'Campaña 2026'
JOIN app_user u ON u.username = 'lider'
WHERE t.name = 'Pathfinders'
ON CONFLICT DO NOTHING;
