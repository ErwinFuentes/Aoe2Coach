"""Read one AoE2 DE replay (.aoe2record) and print what the coach needs as JSON on stdout.

Called by the .NET API (PythonReplayParser) as:  python -I parse_replay.py <file>

Output is always one JSON object and exit code 0, also when the replay can't be read:
  {"ok": true,  "gameBuild": 188329, "saveVersion": 68.9, "map": "Arabia", "durationSeconds": 1520,
   "playedAtUtc": "2026-12-07T20:48:27Z", "gameId": "c4e70d7e-...", "rated": true, "players": [...]}
  {"ok": false, "error": "...", "gameBuild": 188329, "saveVersion": 68.9, "campaign": false}
"campaign" is true when the header names a campaign mission: those games can't be read, and aren't coached anyway.
A non-zero exit code means the script itself crashed (bad arguments, mgz not installed).
"""
import json
import re
import struct
import sys
import zlib
from datetime import timezone

from mgz.fast import header as fast_header
from mgz.model import parse_match

AI_PROFILE_IDS = {None, 0, -1, 4294967295}  # how mgz reports "no Steam/Xbox profile"
HUMAN_TYPE = 2  # player type in the DE header: 2 = human, 4 = computer
# Campaign missions: the lobby names the campaign mod, or the mission id ("acam3", "rcam1", ...).
CAMPAIGN_MARKER = re.compile(rb"SUBSCRIBEDMODS:CAMPAIGNS|\x60\x0a\x05\x00[a-z]cam\d")


def read_version(path):
    """Read only the start of the header: works even when the full parse fails."""
    with open(path, "rb") as f:
        data = fast_header.decompress(f)
        _, _, save, _ = fast_header.parse_version(data, f)
        build = struct.unpack("<I", data.read(4))[0] if save >= 25.22 else None
    return build, round(save, 2)


def is_campaign(path):
    try:
        with open(path, "rb") as f:
            return CAMPAIGN_MARKER.search(fast_header.decompress(f).getvalue()) is not None
    except Exception:  # only a hint for the message: never let it crash the script
        return False


def read_player_types(path):
    """Player number -> True when the header says it's a human (not the AI)."""
    with open(path, "rb") as f:
        header = fast_header.parse(f)
    players = (header.get("de") or {}).get("players") or []
    return {p["number"]: p["type"] == HUMAN_TYPE for p in players}


def parse(path):
    try:
        build, save = read_version(path)
    except Exception as e:  # not even the header start is readable: not a replay (or a truncated one)
        return {"ok": False, "error": f"Not a readable replay file ({type(e).__name__}).",
                "gameBuild": None, "saveVersion": None, "campaign": False}
    try:
        with open(path, "rb") as f:
            match = parse_match(f)
        humans = read_player_types(path)
    except Exception as e:  # mgz raises RuntimeError, AssertionError, struct.error, ...
        return {"ok": False, "error": f"{type(e).__name__}: {e}"[:300], "gameBuild": build, "saveVersion": save,
                "campaign": is_campaign(path)}

    # mgz sets winner=False for everyone when the result isn't in the file: report "unknown" instead.
    result_known = any(p.winner for p in match.players)
    players = []
    for p in match.players:
        is_human = humans.get(p.number, p.profile_id not in AI_PROFILE_IDS)
        players.append({
            "number": p.number,
            "name": p.name or "AI",
            "civilization": p.civilization,
            "isAi": not is_human,
            "profileId": p.profile_id if is_human else None,
            "won": bool(p.winner) if result_known else None,
        })

    return {
        "ok": True,
        "gameBuild": build,
        "saveVersion": save,
        "map": match.map.name,
        "durationSeconds": int(match.duration.total_seconds()),
        "playedAtUtc": to_utc(match.timestamp),
        "gameId": match.guid or None,
        "rated": match.rated,
        "players": players,
    }


def to_utc(timestamp):
    """mgz builds the start time with datetime.fromtimestamp: naive, in this machine's time zone.
    astimezone() on a naive value assumes that same zone, so this gives back the real UTC moment."""
    if timestamp is None:
        return None
    return timestamp.astimezone(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("usage: python -I parse_replay.py <file.aoe2record>", file=sys.stderr)
        sys.exit(2)
    sys.stdout.reconfigure(encoding="utf-8")  # player names can contain any Unicode
    try:
        result = parse(sys.argv[1])
    except (OSError, ValueError, struct.error, EOFError, zlib.error) as e:  # not a replay at all, or unreadable file
        result = {"ok": False, "error": f"Not a readable replay file ({type(e).__name__}).", "gameBuild": None, "saveVersion": None,
                  "campaign": False}
    print(json.dumps(result, ensure_ascii=False))
