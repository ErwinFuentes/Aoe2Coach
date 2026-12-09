"""Read one AoE2 DE replay (.aoe2record) and print what the coach needs as JSON on stdout.

Called by the .NET API (PythonReplayParser) as:  python -I parse_replay.py <file>

Output is always one JSON object and exit code 0, also when the replay can't be read:
  {"ok": true,  "gameBuild": 188329, "saveVersion": 68.9, "map": "Arabia", "durationSeconds": 1520,
   "playedAtUtc": "2026-12-07T20:48:27Z", "gameId": "c4e70d7e-...", "rated": true, "players": [...],
   "ageUps": [{"player": 1, "age": "Feudal", "seconds": 526.9}, ...],
   "research": [{"player": 1, "technology": "Feudal Age", "seconds": 396.0}, ...],
   "townCenter": [{"player": 1, "item": "Villager", "count": 3, "seconds": 0.4}, ...]}
  {"ok": false, "error": "...", "gameBuild": 188329, "saveVersion": 68.9, "campaign": false}
"ageUps" is when an age was reached (the game's own "advanced to" message); "research" is every research
click, so it can contain double clicks and cancelled research. The AI's clicks are not in the file.
"townCenter" is every villager and research click on each player's first Town Center (the building of their
first villager click), for the TC idle time (US-06). A click is recorded even when the game refused it (not
enough food), so the .NET side treats these as an upper bound of the TC's work.
Only raw facts are reported here: the .NET side computes the metrics, so the rules live (and are tested) in one place.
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

AGE_NAMES = {"FEUDAL_AGE": "Feudal", "CASTLE_AGE": "Castle", "IMPERIAL_AGE": "Imperial"}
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
            # mgz counts the AI's own commands too (600+ "actions" a minute), which means nothing for coaching.
            "eapm": p.eapm if is_human else None,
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
        "ageUps": [
            {"player": u.player.number, "age": AGE_NAMES[u.age.name], "seconds": seconds(u.timestamp)}
            for u in match.uptimes if u.player is not None and u.age.name in AGE_NAMES
        ],
        "research": [
            {"player": i.player.number, "technology": i.param, "seconds": seconds(i.timestamp)}
            for i in match.inputs if i.type == "Research" and i.player is not None and i.param
        ],
        "townCenter": town_center_clicks(match),
    }


def town_center_clicks(match):
    """Villager and research clicks on each player's first TC. A villager click on several selected buildings
    spreads its amount over them in turn, so the first TC gets every len(ids)-th villager.
    "Unqueue" (cancel) clicks are left out: mgz can't tell which building they were for."""
    first_tc = {}
    for i in match.inputs:
        ids = (i.payload or {}).get("object_ids") or []
        if i.player is not None and i.type == "Queue" and i.param == "Villager" and ids and i.player.number not in first_tc:
            first_tc[i.player.number] = ids[0]

    clicks = []
    for i in match.inputs:
        if i.player is None or i.type not in ("Queue", "Research") or not i.param:
            continue
        tc = first_tc.get(i.player.number)
        ids = (i.payload or {}).get("object_ids") or []
        if tc not in ids:
            continue
        if i.type == "Queue":
            if i.param != "Villager":
                continue
            count = sum(1 for k in range(i.payload.get("amount") or 1) if ids[k % len(ids)] == tc)
        else:
            count = 1
        if count:
            clicks.append({"player": i.player.number, "item": i.param, "count": count, "seconds": seconds(i.timestamp)})
    return clicks


def seconds(timestamp):
    return round(timestamp.total_seconds(), 1)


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
