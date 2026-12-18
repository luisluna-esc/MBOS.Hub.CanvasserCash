-- =====================================================================
-- DATOS DE PRUEBA (opcional). Requiere seedCampaign.sql.
-- Borrar con demoDataCleanup.sql.
-- =====================================================================
INSERT INTO canvasser (team_id, full_name, is_active)
SELECT t.team_id, t.name || ' - Participante ' || n, TRUE
FROM team t
JOIN campaign c ON c.campaign_id = t.campaign_id AND c.name = 'Campaña 2026'
CROSS JOIN generate_series(1, 4) AS n
WHERE NOT EXISTS (SELECT 1 FROM canvasser x WHERE x.team_id = t.team_id);

-- Reportes de los últimos 10 días, con valores pseudoaleatorios estables.
INSERT INTO daily_report (canvasser_id, report_date, hours, presentations, books, has_bonus, earned_cash, notes)
SELECT v.canvasser_id, v.d, v.h, v.p, v.b, v.bonus,
       v.h * c.hour_value + v.p * c.presentation_value + v.b * c.book_value + CASE WHEN v.bonus THEN c.bonus_value ELSE 0 END,
       'Dato de prueba'
FROM (
    SELECT k.canvasser_id, k.team_id, d::date AS d,
           (4 + (k.canvasser_id * 7 + EXTRACT(DAY FROM d)::int) % 7)::numeric AS h,
           (10 + (k.canvasser_id * 11 + EXTRACT(DAY FROM d)::int * 3) % 25) AS p,
           ((k.canvasser_id + EXTRACT(DAY FROM d)::int) % 4) AS b,
           ((k.canvasser_id + EXTRACT(DAY FROM d)::int) % 5 = 0) AS bonus
    FROM canvasser k
    CROSS JOIN generate_series(DATE '2026-12-05', DATE '2026-12-14', INTERVAL '1 day') AS d
) v
JOIN team t ON t.team_id = v.team_id
JOIN campaign c ON c.campaign_id = t.campaign_id
ON CONFLICT (canvasser_id, report_date) DO NOTHING;

INSERT INTO prize (campaign_id, name, description, price, stock, is_active)
SELECT c.campaign_id, p.name, p.description, p.price, p.stock, TRUE
FROM campaign c
CROSS JOIN (VALUES
    ('Gorra ColporCash', 'Gorra bordada de la campaña', 300::numeric, 20),
    ('Camiseta', 'Camiseta oficial de la campaña', 600::numeric, 15),
    ('Biblia de estudio', 'Biblia de estudio tapa dura', 1500::numeric, 5),
    ('Snack', 'Refresco y snack', 80::numeric, NULL)
) AS p(name, description, price, stock)
WHERE c.name = 'Campaña 2026'
  AND NOT EXISTS (SELECT 1 FROM prize x WHERE x.campaign_id = c.campaign_id);

INSERT INTO redemption (canvasser_id, prize_id, quantity, unit_price, total, redemption_date, notes)
SELECT k.canvasser_id, p.prize_id, 1, p.price, p.price, DATE '2026-12-15', 'Dato de prueba'
FROM canvasser k
JOIN team t ON t.team_id = k.team_id
JOIN prize p ON p.campaign_id = t.campaign_id AND p.name = 'Gorra ColporCash'
WHERE k.full_name LIKE '% - Participante 1'
  AND NOT EXISTS (SELECT 1 FROM redemption r WHERE r.canvasser_id = k.canvasser_id);

UPDATE prize p SET stock = p.stock - x.qty
FROM (SELECT prize_id, SUM(quantity) AS qty FROM redemption WHERE notes = 'Dato de prueba' GROUP BY prize_id) x
WHERE p.prize_id = x.prize_id AND p.name = 'Gorra ColporCash' AND p.stock = 20;
