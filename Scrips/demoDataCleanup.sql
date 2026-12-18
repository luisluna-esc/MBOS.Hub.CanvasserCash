-- Borra los datos de prueba de demoData.sql (deja campaña, equipos y usuarios).
DELETE FROM redemption WHERE notes = 'Dato de prueba';
DELETE FROM daily_report WHERE notes = 'Dato de prueba';
DELETE FROM prize p WHERE NOT EXISTS (SELECT 1 FROM redemption r WHERE r.prize_id = p.prize_id)
  AND p.name IN ('Gorra ColporCash', 'Camiseta', 'Biblia de estudio', 'Snack');
DELETE FROM canvasser k WHERE k.full_name LIKE '% - Participante %'
  AND NOT EXISTS (SELECT 1 FROM daily_report d WHERE d.canvasser_id = k.canvasser_id)
  AND NOT EXISTS (SELECT 1 FROM redemption r WHERE r.canvasser_id = k.canvasser_id);
