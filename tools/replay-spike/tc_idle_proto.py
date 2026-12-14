"""Prototype of the US-06 rule before writing it in C#: simulate the first TC's queue and sum idle time.
Check: the simulated end of the Feudal/Castle research should match the real "advanced to" time.
Usage: .venv python tc_idle_proto.py <replay>"""
import sys

from mgz.model import parse_match

TIMES = {"Villager": 25, "Loom": 25, "Feudal Age": 130, "Castle Age": 160, "Imperial Age": 190,
         "Town Watch": 25, "Wheelbarrow": 75, "Hand Cart": 55, "Town Patrol": 40}

match = parse_match(open(sys.argv[1], "rb"))
reached = {(u.player.number, u.age.name): u.timestamp.total_seconds() for u in match.uptimes}

for p in match.players:
    first_vil = next((i for i in match.inputs if i.player and i.player.number == p.number
                      and i.type == "Queue" and i.param == "Villager"), None)
    if first_vil is None:
        print(f"{p.name}: no villager commands (AI?)")
        continue
    tc = first_vil.payload["object_ids"][0]
    adds, seen_tech = [], set()
    for i in match.inputs:
        if not i.player or i.player.number != p.number or tc not in (i.payload or {}).get("object_ids", []):
            continue
        t = i.timestamp.total_seconds()
        if i.type == "Queue" and i.param == "Villager":
            ids = i.payload["object_ids"]
            # amount spread over the selected buildings; this TC gets every len(ids)-th unit
            share = sum(1 for k in range(i.payload["amount"]) if ids[k % len(ids)] == tc)
            adds += [(t, "Villager")] * share
        elif i.type == "Research" and i.param in TIMES and i.param not in seen_tech:
            seen_tech.add(i.param)
            adds.append((t, i.param))

    end = reached.get((p.number, "CASTLE_AGE"), match.duration.total_seconds())
    free_at, idle, queue, k, log = 0.0, {"Dark": 0.0, "Feudal": 0.0}, [], 0, []
    feudal_at = reached.get((p.number, "FEUDAL_AGE"), end)

    def add_idle(a, b):
        if b <= a: return
        idle["Dark"] += max(0, min(b, feudal_at) - a)
        idle["Feudal"] += max(0, b - max(a, feudal_at))

    t = 0.0
    while t < end:
        while k < len(adds) and adds[k][0] <= t:
            queue.append(adds[k]); k += 1
        if queue:
            _, item = queue.pop(0)
            start = t
            t = start + TIMES[item]
            if item.endswith("Age"):
                log.append(f"{item} simulated {start/60:.0f}:{start%60:04.1f} -> {t/60:.0f}:{t%60:04.1f}")
        else:
            nxt = adds[k][0] if k < len(adds) else end
            nxt = min(nxt, end)
            add_idle(t, nxt)
            t = nxt if nxt > t else t + 0.1
    print(f"{p.name} ({p.civilization}) TC {tc}: idle Dark {idle['Dark']:.0f}s, Feudal {idle['Feudal']:.0f}s")
    for line in log: print("   ", line)
    print("    real: Feudal", round(reached.get((p.number, 'FEUDAL_AGE'), -1)), "Castle", round(reached.get((p.number, 'CASTLE_AGE'), -1)))
