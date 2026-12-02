-- 0001: initial schema.
-- DbUp runs each script once, in name order, and records it in dbo.SchemaVersions.
-- Never edit a script that has already run: add a new numbered script instead.

CREATE TABLE dbo.Civilizations
(
    Id         INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Civilizations PRIMARY KEY,
    Name       NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Civilizations_Name UNIQUE,
    Specialty  NVARCHAR(50)      NOT NULL
);

CREATE TABLE dbo.Maps
(
    Id    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Maps PRIMARY KEY,
    Name  NVARCHAR(80)      NOT NULL CONSTRAINT UQ_Maps_Name UNIQUE
);

CREATE TABLE dbo.Players
(
    Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Players PRIMARY KEY,
    ProfileId   BIGINT            NOT NULL CONSTRAINT UQ_Players_ProfileId UNIQUE,
    Name        NVARCHAR(100)     NOT NULL,
    Country     CHAR(2)           NULL,
    CurrentElo  INT               NOT NULL
);

CREATE TABLE dbo.Matches
(
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Matches PRIMARY KEY,
    ExternalMatchId  BIGINT            NOT NULL CONSTRAINT UQ_Matches_ExternalMatchId UNIQUE,
    MapId            INT               NOT NULL CONSTRAINT FK_Matches_Maps REFERENCES dbo.Maps (Id),
    PlayedAtUtc      DATETIME2(0)      NOT NULL,
    DurationSeconds  INT               NOT NULL CONSTRAINT CK_Matches_Duration CHECK (DurationSeconds >= 0),
    Leaderboard      NVARCHAR(50)      NOT NULL
);

CREATE INDEX IX_Matches_PlayedAtUtc ON dbo.Matches (PlayedAtUtc DESC);
CREATE INDEX IX_Matches_MapId ON dbo.Matches (MapId);

CREATE TABLE dbo.MatchPlayers
(
    MatchId         INT NOT NULL CONSTRAINT FK_MatchPlayers_Matches REFERENCES dbo.Matches (Id) ON DELETE CASCADE,
    PlayerId        INT NOT NULL CONSTRAINT FK_MatchPlayers_Players REFERENCES dbo.Players (Id),
    CivilizationId  INT NOT NULL CONSTRAINT FK_MatchPlayers_Civilizations REFERENCES dbo.Civilizations (Id),
    Team            INT NOT NULL,
    EloBefore       INT NOT NULL,
    Won             BIT NOT NULL,
    CONSTRAINT PK_MatchPlayers PRIMARY KEY (MatchId, PlayerId)
);

-- Covering index for the "win rate by civ" aggregation.
CREATE INDEX IX_MatchPlayers_Civilization ON dbo.MatchPlayers (CivilizationId) INCLUDE (Won, PlayerId);
-- Player history lookups.
CREATE INDEX IX_MatchPlayers_PlayerId ON dbo.MatchPlayers (PlayerId) INCLUDE (Won, CivilizationId);
