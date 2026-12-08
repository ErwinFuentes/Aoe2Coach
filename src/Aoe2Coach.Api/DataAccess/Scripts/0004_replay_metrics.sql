-- 0004: per-player metrics of imported games (phase 3: US-05 age-ups, Loom, US-08 eAPM).
-- Calculated from the raw replay, never typed in: MetricsVersion says which rules made them, so older
-- games can be calculated again when a rule changes (POST /api/replays/metrics/recalculate).

ALTER TABLE dbo.Replays ADD MetricsVersion INT NULL;

-- One row per player per game. All times are whole seconds of game time; NULL = didn't happen
-- (age not reached, no Loom) or not recorded (the AI's clicks, the AI's eAPM).
CREATE TABLE dbo.ReplayParticipantMetrics
(
    ReplayId              INT NOT NULL,
    Number                INT NOT NULL,
    LoomSeconds           INT NULL,
    FeudalClickSeconds    INT NULL,
    FeudalSeconds         INT NULL,
    CastleClickSeconds    INT NULL,
    CastleSeconds         INT NULL,
    ImperialClickSeconds  INT NULL,
    ImperialSeconds       INT NULL,
    Eapm                  INT NULL,
    CONSTRAINT PK_ReplayParticipantMetrics PRIMARY KEY (ReplayId, Number),
    -- Deleting a replay deletes its participants, which deletes their metrics.
    CONSTRAINT FK_ReplayParticipantMetrics_Participants FOREIGN KEY (ReplayId, Number)
        REFERENCES dbo.ReplayParticipants (ReplayId, Number) ON DELETE CASCADE
);
