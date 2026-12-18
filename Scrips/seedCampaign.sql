-- =====================================================================
-- Campaña inicial con la hoja "Configuracion" del Excel ColporCash.xlsx:
--   1 hora = 10, 1 presentación = 15, 1 libro = 50, bono extra = 100
--   Equipos: Pathfinders, Centinelas, Gedeones
-- =====================================================================
INSERT INTO campaign (name, start_date, end_date, hour_value, presentation_value, book_value, bonus_value, bonus_goal, is_active)
SELECT 'Campaña 2026', DATE '2026-12-01', NULL, 10, 15, 50, 100, '30 presentaciones / 10 horas de trabajo', TRUE
WHERE NOT EXISTS (SELECT 1 FROM campaign WHERE name = 'Campaña 2026');

INSERT INTO team (campaign_id, name, leader_user_id, is_active)
SELECT c.campaign_id, t.name, u.app_user_id, TRUE
FROM campaign c
CROSS JOIN (VALUES ('Pathfinders', 'lider'), ('Centinelas', NULL), ('Gedeones', NULL)) AS t(name, leader)
LEFT JOIN app_user u ON u.username = t.leader
WHERE c.name = 'Campaña 2026'
ON CONFLICT (campaign_id, name) DO NOTHING;
