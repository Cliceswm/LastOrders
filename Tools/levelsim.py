# Optional helper: python3 Tools/levelsim.py Assets/LastOrders/Resources/Levels/order_001.txt
# Checks a level can be completed, has no stuck spots, and gives the fewest-shot count (useful for setting par).
"""Approximate physics simulation of Last Orders levels.

Mirrors the Unity tuning: max speed 17, gravity 9.81 * 1.6, pint box 0.6 x 0.9,
friction (pint 0.6 with bar 0.9 / puddle 0.02, geometric mean), small bounce.
For every resting spot it tries many launches and builds a graph, then reports:
  - fewest shots from the start and from each customer to the goal
  - spots where the pint could get stuck (no way to the goal or to the water)
"""
import math, sys
from collections import deque

G = 9.81 * 1.6
VMAX = 17.0
HW, HH = 0.25, 0.47
DT = 1 / 120
SOLID = set("X#~")
MU_BAR = math.sqrt(0.6 * 0.9)
MU_PUD = math.sqrt(0.6 * 0.02)
BOUNCE = 0.15


def load(path):
    lines = open(path).read().replace("\r", "").split("\n")
    i = [k for k, l in enumerate(lines) if l.strip().lower() == "map:"][0]
    rows = [l.rstrip() for l in lines[i + 1:] if l.strip()]
    meta = {}
    for l in lines[:i]:
        if ":" in l and not l.strip().startswith("//"):
            k, v = l.split(":", 1)
            meta[k.strip()] = v.strip()
    H, W = len(rows), max(len(r) for r in rows)
    grid = {}
    for r, row in enumerate(rows):
        y = H - 1 - r
        for x in range(W):
            grid[(x, y)] = row[x] if x < len(row) else "-"
    return grid, W, H, meta


class Level:
    def __init__(self, path):
        self.g, self.W, self.H, self.meta = load(path)
        self.customers = {}
        for (x, y), c in self.g.items():
            if c == "S":
                self.start = (x + 0.5, float(y))
            if c.isdigit() and c != "0":
                self.customers[int(c)] = (x, y)
        self.goal = max(self.customers)

    def cell(self, x, y):
        return self.g.get((x, y), "X")

    def cells_overlapping(self, cx, cy):
        x0, x1 = math.floor(cx - HW), math.floor(cx + HW - 1e-9)
        y0, y1 = math.floor(cy - HH), math.floor(cy + HH - 1e-9)
        for x in range(x0, x1 + 1):
            for y in range(y0, y1 + 1):
                yield x, y, self.cell(x, y)

    def solid_hit(self, cx, cy):
        return [(x, y, c) for x, y, c in self.cells_overlapping(cx, cy) if c in SOLID]

    def triggers(self, cx, cy, touched):
        water = False
        for x, y, c in self.cells_overlapping(cx, cy):
            if c == "W":
                water = True
            elif c.isdigit() and c != "0":
                # customer trigger is 0.9 x 1 in the middle of the cell
                if abs(cx - (x + 0.5)) < 0.45 + HW:
                    touched.add(int(c))
        return water

    def support(self, cx, bottom):
        y = math.floor(bottom - 0.01)
        mats = []
        for x in range(math.floor(cx - HW), math.floor(cx + HW - 1e-9) + 1):
            c = self.cell(x, y)
            if c in SOLID:
                mats.append(c)
        return mats

    def shoot(self, sx, sbottom, vx, vy):
        """Returns ('goal'|'water'|'rest'|'lost', (x, bottom) or None, touched customers)."""
        cx, cy = sx, sbottom + HH + 0.02
        touched = set()
        grounded = False
        t = 0.0
        while t < 12.0:
            t += DT
            if grounded:
                mats = self.support(cx, cy - HH)
                if not mats:
                    grounded = False
                    continue
                mu = MU_PUD if all(m == "~" for m in mats) else MU_BAR
                dec = mu * G * DT
                if abs(vx) <= dec:
                    return ("rest", (round(cx * 4) / 4, round(cy - HH)), touched)
                vx -= math.copysign(dec, vx)
                nx = cx + vx * DT
                if self.solid_hit(nx, cy):
                    return ("rest", (round(cx * 4) / 4, round(cy - HH)), touched)
                cx = nx
            else:
                vy -= G * DT
                nx, ny = cx + vx * DT, cy + vy * DT
                hits = self.solid_hit(nx, ny)
                if hits:
                    # resolve axis by axis
                    if not self.solid_hit(nx, cy):
                        # vertical collision
                        if vy < 0:
                            top = max(y + 1 for x, y, c in hits)
                            cy = top + HH
                            if abs(vy) * BOUNCE > 1.0:
                                vy = -vy * BOUNCE
                            else:
                                vy = 0.0
                                grounded = True
                            cx = nx
                        else:
                            vy = -vy * BOUNCE
                    elif not self.solid_hit(cx, ny):
                        vx = -vx * BOUNCE
                        cy = ny
                    else:
                        vx, vy = -vx * BOUNCE, -vy * BOUNCE
                else:
                    cx, cy = nx, ny
                if not grounded and abs(vx) < 0.05 and abs(vy) < 0.05 and self.support(cx, cy - HH):
                    return ("rest", (round(cx * 4) / 4, round(cy - HH)), touched)
            if self.triggers(cx, cy, touched):
                return ("water", None, touched)
            if self.goal in touched:
                return ("goal", None, touched)
            if cy < -3:
                return ("water", None, touched)
        return ("lost", None, touched)


def shots():
    for a in range(0, 360, 3):
        r = math.radians(a)
        for p in [0.1 + 0.05 * k for k in range(19)]:
            yield VMAX * p * math.cos(r), VMAX * p * math.sin(r)


SHOTS = list(shots())


def analyse(path):
    L = Level(path)
    edges = {}
    water_rate = {}
    q = deque([L.start])
    seen = {L.start}
    starts = [L.start] + [(x + 0.5, float(y)) for n, (x, y) in sorted(L.customers.items()) if n != L.goal]
    for s in starts[1:]:
        if s not in seen:
            seen.add(s); q.append(s)
    while q:
        node = q.popleft()
        out = set(); wet = 0
        for vx, vy in SHOTS:
            kind, pos, touched = L.shoot(node[0], node[1], vx, vy)
            if kind == "goal":
                out.add("GOAL")
            elif kind == "water":
                out.add("WATER"); wet += 1
            elif kind == "rest":
                out.add(pos)
                if pos not in seen:
                    seen.add(pos); q.append(pos)
            # customers touched become checkpoints (reachable by respawn)
            for n in touched:
                cx, cy = L.customers[n]
                out.add(("CUST", n))
        edges[node] = out
        water_rate[node] = wet / len(SHOTS)

    def dist_to_goal(src):
        dq = deque([(src, 0)]); vis = {src}
        while dq:
            n, d = dq.popleft()
            for m in edges.get(n, ()):
                if m == "GOAL":
                    return d + 1
                if isinstance(m, tuple) and len(m) == 2 and isinstance(m[0], float) and m not in vis:
                    vis.add(m); dq.append((m, d + 1))
        return None

    name = L.meta.get("name"); par = L.meta.get("par")
    print(f"== {path.split('/')[-1]}  '{name}'  par {par}  ({L.W}x{L.H}), resting spots: {len(edges)}")
    print(f"   start -> goal: {dist_to_goal(L.start)} shots minimum")
    for n, (x, y) in sorted(L.customers.items()):
        if n == L.goal: continue
        s = (x + 0.5, float(y))
        print(f"   customer {n} -> goal: {dist_to_goal(s)} shots; water chance from there {water_rate[s]:.0%}")
    stuck = [n for n in edges if dist_to_goal(n) is None and "WATER" not in edges[n]]
    print(f"   stuck spots (no way to goal or water): {stuck if stuck else 'none'}")
    nogoal = [n for n in edges if dist_to_goal(n) is None]
    print(f"   spots that can only escape via water: {len(nogoal)}")
    # path reconstruction
    return L, edges


if __name__ == "__main__":
    for p in sys.argv[1:]:
        analyse(p)
