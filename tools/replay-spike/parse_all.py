"""Spike: try every replay; report success per game version, game type and player count."""
import re
import sys
import time
from collections import Counter, defaultdict
from pathlib import Path
from mgz.model import parse_match

folder = Path(sys.argv[1])
by_version = defaultdict(Counter)
shapes = Counter()
errors = Counter()
start = time.time()

for path in sorted(folder.glob("*.aoe2record")):
    v = re.search(r"v(\d+\.\d+\.\d+)", path.name)
    version = v.group(1) if v else "?"
    kind = path.name.split(" ")[0]  # MP / SP
    try:
        with path.open("rb") as f:
            m = parse_match(f)
        by_version[(version, kind)]["ok"] += 1
        sizes = "v".join(str(len(t)) for t in m.teams) or f"{len(m.players)} players, no teams"
        shapes[f"{kind} {sizes}"] += 1
    except Exception as e:
        by_version[(version, kind)]["fail"] += 1
        errors[f"{type(e).__name__}: {str(e)[:60]}"] += 1

print(f"parsed in {time.time() - start:.0f}s")
for (version, kind), c in sorted(by_version.items()):
    print(f"  {version} {kind}: ok={c['ok']} fail={c['fail']}")
print("game shapes (parsed only):", shapes.most_common())
print("errors:", errors.most_common(5))
