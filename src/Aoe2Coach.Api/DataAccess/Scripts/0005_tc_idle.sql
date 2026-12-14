-- 0005: US-06 TC idle time. Seconds the first Town Center did nothing, per age, simulated from the clicks.
-- A lower bound: refused clicks (not enough food) are recorded too and look like work. NULL = not recorded
-- (the AI) or age not played. Existing games get them via POST /api/replays/metrics/recalculate (version 2).

ALTER TABLE dbo.ReplayParticipantMetrics ADD
    TcIdleDarkSeconds   INT NULL,
    TcIdleFeudalSeconds INT NULL;
