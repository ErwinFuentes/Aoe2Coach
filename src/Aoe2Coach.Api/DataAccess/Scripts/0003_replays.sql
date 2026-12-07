-- 0003: uploaded replays (US-02) and the import log (US-03).
-- Real games get their own tables instead of dbo.Matches: a replay has no Elo, can be against the AI
-- (no profile id), can have an unknown result, and can name civs and maps the sample catalog doesn't have.

CREATE TABLE dbo.Replays
(
    Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Replays PRIMARY KEY,
    -- SHA-256 of the file in lowercase hex. Unique, so the same file is never imported twice.
    FileHash         CHAR(64)          NOT NULL CONSTRAINT UQ_Replays_FileHash UNIQUE,
    FileName         NVARCHAR(260)     NOT NULL,
    FileSizeBytes    BIGINT            NOT NULL,
    UploadedAtUtc    DATETIME2(0)      NOT NULL,
    Status           VARCHAR(20)       NOT NULL CONSTRAINT CK_Replays_Status CHECK (Status IN ('Imported', 'Rejected')),
    -- Why it was rejected, one reason per line. NULL when imported.
    Problems         NVARCHAR(2000)    NULL,

    -- What the parser read; NULL when the file couldn't be read that far.
    GameBuild        INT               NULL,
    SaveVersion      DECIMAL(6, 2)     NULL,
    PlayedAtUtc      DATETIME2(0)      NULL,
    -- The game's GUID: every player's recording of one game shares it.
    GameId           VARCHAR(64)       NULL,
    Map              NVARCHAR(80)      NULL,
    DurationSeconds  INT               NULL CONSTRAINT CK_Replays_Duration CHECK (DurationSeconds >= 0),
    Rated            BIT               NULL,
    VsAi             BIT               NOT NULL CONSTRAINT DF_Replays_VsAi DEFAULT (0)
);

-- The match list shows the newest games first.
CREATE INDEX IX_Replays_PlayedAtUtc ON dbo.Replays (PlayedAtUtc DESC);

CREATE TABLE dbo.ReplayParticipants
(
    ReplayId      INT            NOT NULL CONSTRAINT FK_ReplayParticipants_Replays REFERENCES dbo.Replays (Id) ON DELETE CASCADE,
    -- Player number in the game (1-8).
    Number        INT            NOT NULL,
    Name          NVARCHAR(100)  NOT NULL,
    Civilization  NVARCHAR(50)   NOT NULL,
    IsAi          BIT            NOT NULL,
    ProfileId     BIGINT         NULL,
    -- NULL when the replay doesn't record the result.
    Won           BIT            NULL,
    CONSTRAINT PK_ReplayParticipants PRIMARY KEY (ReplayId, Number)
);
