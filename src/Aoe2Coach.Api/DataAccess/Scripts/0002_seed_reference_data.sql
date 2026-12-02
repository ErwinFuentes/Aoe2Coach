-- 0002: reference data (civilizations and maps).
-- MERGE makes the script safe to run against a database that already has some rows.

MERGE dbo.Civilizations AS target
USING (VALUES
    (N'Britons',     N'Archers'),
    (N'Franks',      N'Cavalry'),
    (N'Mongols',     N'Cavalry Archers'),
    (N'Aztecs',      N'Infantry'),
    (N'Mayans',      N'Archers'),
    (N'Huns',        N'Cavalry'),
    (N'Byzantines',  N'Defensive'),
    (N'Chinese',     N'Archers'),
    (N'Japanese',    N'Infantry'),
    (N'Persians',    N'Cavalry'),
    (N'Vikings',     N'Infantry'),
    (N'Teutons',     N'Infantry'),
    (N'Goths',       N'Infantry'),
    (N'Ethiopians',  N'Archers'),
    (N'Lithuanians', N'Cavalry'),
    (N'Magyars',     N'Cavalry'),
    (N'Turks',       N'Gunpowder'),
    (N'Spanish',     N'Gunpowder'),
    (N'Celts',       N'Siege'),
    (N'Saracens',    N'Camels')
) AS source (Name, Specialty)
ON target.Name = source.Name
WHEN MATCHED THEN UPDATE SET Specialty = source.Specialty
WHEN NOT MATCHED THEN INSERT (Name, Specialty) VALUES (source.Name, source.Specialty);

MERGE dbo.Maps AS target
USING (VALUES
    (N'Arabia'), (N'Arena'), (N'Black Forest'), (N'Nomad'),
    (N'Islands'), (N'Megarandom'), (N'Gold Rush')
) AS source (Name)
ON target.Name = source.Name
WHEN NOT MATCHED THEN INSERT (Name) VALUES (source.Name);
