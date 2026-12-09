"""Spike for US-06 (TC idle time): what does mgz record about Town Centre work?
Prints every input/action type with counts, then the TC-related ones for player 1 in time order.
Usage: .venv python tc_queue.py <replay>"""
import collections
import sys

from mgz.model import parse_match

with open(sys.argv[1], "rb") as f:
    match = parse_match(f)

print("input types:", collections.Counter(i.type for i in match.inputs).most_common())
print("action types:", collections.Counter(a.type.name for a in match.actions).most_common(25))

for p in match.players:
    print(f"\nplayer {p.number} {p.name} {p.civilization}")
    for i in match.inputs:
        if i.player is None or i.player.number != p.number:
            continue
        if i.type in ("Queue", "Unqueue", "Research") or "queue" in (i.type or "").lower():
            if i.timestamp.total_seconds() > 1500:
                break
            print(f"  {str(i.timestamp)[2:10]} {i.type:9} {i.param!s:22} {i.payload}")
