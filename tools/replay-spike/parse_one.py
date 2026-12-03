"""Spike: what does mgz give us for one of the user's replays?"""
import sys
from collections import Counter
from mgz.model import parse_match

sys.stdout.reconfigure(encoding="utf-8")  # player names can contain any Unicode
path = sys.argv[1]
with open(path, "rb") as f:
    m = parse_match(f)

print("map:", m.map.name, "| duration:", m.duration, "| version:", m.version, m.game_version)
print("type:", m.type, "| teams:", [[p.name for p in t] for t in m.teams])
for p in m.players:
    print(f"  player {p.number}: {p.name!r} civ={p.civilization} winner={p.winner} "
          f"profile={p.profile_id} eapm={getattr(p, 'eapm', None)}")

print("inputs:", len(m.inputs), "| actions:", len(m.actions))
print("input types:", Counter(i.type for i in m.inputs).most_common(12))

print("age-ups and key researches:")
for i in m.inputs:
    if i.type == "Research" and i.param and ("Age" in i.param or i.param in ("Loom", "Wheelbarrow", "Double-Bit Axe", "Horse Collar")):
        print(f"  {str(i.timestamp):>15}  {i.player.name:<20} {i.param}")

print("first queued units of each player (first 8):")
for p in m.players:
    q = [f"{str(i.timestamp)[:7]} {i.param}" for i in m.inputs if i.player == p and i.type in ("Queue", "Train")][:8]
    print(f"  {p.name}: {q}")
