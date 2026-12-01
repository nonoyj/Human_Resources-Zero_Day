"""
WHY THIS FILE EXISTS.

There is no C# compiler in the authoring sandbox (BUG-185: seven green gates once passed a file with six
compile errors). The twin invariant in `InboxRules.Build` is a claim about what a seeded generator DOES over
hundreds of day-builds, and reading the code cannot settle it -- the first version of slot 3 looked correct and
orphaned a hostile email in 110 of 320 builds.

So the rule is ported here, statement for statement, including .NET's System.Random (Knuth subtractive) and the
exact 32-bit wrapping of `SeedFor`. Run it before and after any edit to `Build`:

    python3 tools/proofs/inbox_twin_proof.py

BEFORE the v130.51 slot-3 fix: 110 violations of 320 (gate pool), 172 of 320 (shipped 15).
AFTER:                          0 violations of 320 (both pools).

This is a PROOF OF THE RULE, not of the compiled game. It cannot replace `dotnet build`; it exists so that the
rule itself is not shipped on trust.
"""
import json

class NetRandom:
    MBIG = 2147483647
    MSEED = 161803398
    def __init__(self, seed):
        seed = abs(seed) % self.MBIG
        if seed == 0: seed = 1
        mj = self.MSEED - seed
        self.a = [0] * 56
        self.a[55] = mj
        mk = 1
        for i in range(1, 55):
            ii = (21 * i) % 55
            self.a[ii] = mk
            mk = mj - mk
            if mk < 0: mk += self.MBIG
            mj = self.a[ii]
        for _ in range(4):
            for i in range(1, 56):
                self.a[i] -= self.a[1 + (i + 30) % 55]
                if self.a[i] < 0: self.a[i] += self.MBIG
        self.inext = 0
        self.inextp = 21
    def _next(self):
        self.inext += 1
        if self.inext >= 56: self.inext = 1
        self.inextp += 1
        if self.inextp >= 56: self.inextp = 1
        r = self.a[self.inext] - self.a[self.inextp]
        if r == self.MBIG: r -= 1
        if r < 0: r += self.MBIG
        self.a[self.inext] = r
        return r
    def Next(self, maxv):
        if maxv <= 0: return 0
        return int(self._next() * (1.0 / self.MBIG) * maxv)

def w32(x):
    x &= 0xFFFFFFFF
    return x - 0x100000000 if x >= 0x80000000 else x

def seed_for(run, day):
    h = w32(run * 486187739 + day * 7919 + 13)
    h = w32(h ^ (h >> 15))
    return h

def load_pool():
    """The gate's Pool(): m-01..m-05, as the test file writes them."""
    def mk(i, malicious, twin):
        return {"id": i, "malicious": malicious, "twinOf": twin}
    return [mk("m-01", False, None), mk("m-02", False, None), mk("m-03", False, None),
            mk("m-04", True, "m-01"), mk("m-05", True, "m-02")]

def load_shipped():
    import glob
    out = []
    for f in glob.glob("/home/user/content/emails/*.json"):
        d = json.load(open(f, encoding="utf-8"))
        out.append({"id": d["id"], "malicious": bool(d.get("malicious")), "twinOf": d.get("twinOf")})
    return out

FIRST_HOSTILE_DAY = 2
PER_DAY = 3
NEW_SLOT3 = True

def find_twin(h, safe):
    if h is None: return None
    if h.get("twinOf"):
        for s in safe:
            if s["id"] == h["twinOf"]: return s
    for s in safe:
        if s.get("twinOf") == h["id"]: return s
    return None

def build(seed, day, pool, new_slot3=NEW_SLOT3):
    safe = sorted([i for i in pool if not i["malicious"]], key=lambda x: x["id"])
    hostile = sorted([i for i in pool if i["malicious"]], key=lambda x: x["id"])
    items = []
    if not safe and not hostile: return items
    rng = NetRandom(seed_for(seed, day))
    may = day >= FIRST_HOSTILE_DAY and len(hostile) > 0
    first_safe = safe[rng.Next(len(safe))] if safe else None
    pick = None; twin = None
    if may:
        pick = hostile[rng.Next(len(hostile))]
        twin = find_twin(pick, safe)
    third = None
    if new_slot3:
        if may and day >= 4 and len(hostile) > 1:
            cand = hostile[(rng.Next(len(hostile)) + 1) % len(hostile)]
            ct = find_twin(cand, safe)
            if ct is not None and any(i["id"] == ct["id"] for i in items) and not any(i["id"] == cand["id"] for i in items):
                third = cand
    else:
        if may and day >= 4 and len(hostile) > 1:
            third = hostile[(rng.Next(len(hostile)) + 1) % len(hostile)]
    if third is None and safe:
        for attempt in range(len(safe)):
            p = safe[(rng.Next(len(safe)) + attempt) % len(safe)]
            if not any(i["id"] == p["id"] for i in items):
                third = p; break
    if twin is not None:
        items.append(twin)
        if pick is not None: items.append(pick)
    else:
        if first_safe is not None: items.append(first_safe)
        if pick is not None: items.append(pick)
    if third is not None and not any(i["id"] == third["id"] for i in items):
        items.append(third)
    while len(items) > PER_DAY: items.pop()
    while len(items) < 1 and first_safe is not None: items.append(first_safe)
    return items

def violations(pool, new_slot3, seeds=40, days=8):
    bad = []
    for s in range(1, seeds + 1):
        for d in range(1, days + 1):
            got = build(s, d, pool, new_slot3)
            ids = [i["id"] for i in got]
            for it in got:
                if it["malicious"] and it.get("twinOf") and it["twinOf"] not in ids:
                    bad.append((s, d, it["id"], it["twinOf"], ids))
    return bad

for name, pool in (("GATE POOL m-01..m-05", load_pool()), ("SHIPPED 15", load_shipped())):
    for flag, label in ((False, "BEFORE slot-3 fix"), (True, "AFTER  slot-3 fix")):
        bad = violations(pool, flag)
        print(f"{name:22s} {label}: {len(bad):3d} violation(s) of {40*8} day-builds")
        if bad: print("    e.g. seed", bad[0][0], "day", bad[0][1], "->", bad[0][4])
