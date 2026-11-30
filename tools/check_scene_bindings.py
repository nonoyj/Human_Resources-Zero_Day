#!/usr/bin/env python3
"""A binding a builder makes must survive the scene file (BUG-169).

Build Desk Scene builds the desk in the editor, binds every view to the renderer it just made, and SAVES the
scene. Unity only writes what is serialized. A plain `private SpriteRenderer _sr;` is not serialized, so the
saved scene records the view holding null -- and on Play nothing rebinds it. The lamp warned "no renderer is
bound" on a scene whose L_lamp layer was right there, and told the player to rebuild the thing that was fine.

The rule this gate enforces: if the ONLY place a component field is assigned is a Bind/Attach/Initialise method
(which a builder calls), then the field must either be [SerializeField] -- so the assignment is saved -- or the
component must restorable-find it in Awake/Start (so an older scene heals itself).
"""
import os, re, sys

COMPONENT = r"(?:SpriteRenderer|Transform|Camera|AudioSource|Canvas|Renderer|GameObject|BoxCollider2D|TextMesh)"
FIELD = re.compile(r"^\s*(?:\[SerializeField\]\s*)?private\s+(" + COMPONENT + r")\s+(_\w+)\s*;", re.M)
SERIALIZED = re.compile(r"\[SerializeField\]\s*private\s+" + COMPONENT + r"\s+(_\w+)\s*;")
# methods a builder calls from outside: the binding is made at build time and lost on save
BUILDER_CALLED = re.compile(r"(?:public|internal)\s+(?:void|bool|static\s+\w+)\s+(Bind\w*|Attach\w*|Initialise\w*)\s*\(")
# a field assigned from something the component ITSELF creates cannot be stale: it was born this frame.
CREATES = re.compile(r"\b(new\s+GameObject|AddComponent|new\s+Sprite\b|NewLayer\s*\(|NewSprite\s*\()")

def methods(src):
    """crude brace-matched method bodies: name -> body"""
    out = {}
    for m in re.finditer(r"(?:public|private|internal|protected)?\s*(?:static\s+)?(?:void|bool|\w+)\s+(\w+)\s*\([^)]*\)\s*\{", src):
        name = m.group(1); i = src.index("{", m.end() - 1); depth = 0; j = i
        while j < len(src):
            if src[j] == "{": depth += 1
            elif src[j] == "}":
                depth -= 1
                if depth == 0: break
            j += 1
        out.setdefault(name, []).append(src[i:j + 1])
    return out

bad = []
root = "unity/Assets/Scripts"
for dirpath, _, files in os.walk(root):
    for f in files:
        if not f.endswith(".cs"): continue
        p = os.path.join(dirpath, f)
        src = open(p, encoding="utf-8-sig").read()
        serialized = set(SERIALIZED.findall(src))
        ms = methods(src)
        for typ, field in FIELD.findall(src):
            if field in serialized: continue
            assigns = [(n, b) for n, bodies in ms.items() for b in bodies
                       if re.search(r"\b" + field + r"\s*=(?!=)", b)]
            if not assigns: continue                              # never assigned here: not this bug
            # keep only the statements that assign it, and drop the ones that CREATE the object
            stmts = []
            for n, body in assigns:
                for st in re.findall(r"[^;\n]*\b" + field + r"\s*=(?!=)[^;\n]*", body):
                    stmts.append((n, st))
            # an assignment from a helper that CREATES the object is just as safe as a literal `new`
            def creates(st, body=""):
                if CREATES.search(st): return True
                rhs = st.split("=", 1)[1] if "=" in st else ""
                # assigned from a LOCAL the same method created: `var go = new GameObject(..); b._root = go;`
                for ident in re.findall(r"\b([A-Za-z_]\w*)\b", rhs):
                    if re.search(r"\b" + ident + r"\s*=\s*(new\b|\w+\s*\()", body) and \
                       re.search(r"\b" + ident + r"\s*=\s*(new\s+\w+|AddComponent)", body):
                        return True
                for call in re.findall(r"(\w+)\s*\(", rhs):
                    for b in ms.get(call, []):
                        if CREATES.search(b) or re.search(r"AddComponent", b): return True
                return False
            stmts = [(n, st) for n, st in stmts
                     if not creates(st, "".join(b for nn, b in assigns if nn == n))]
            if not stmts: continue                                # every assignment creates its object
            names = {n for n, _ in stmts}
            # "restores itself" means the assigning statement actually RE-OBTAINS a reference. `_sr = null;` in
            # Awake is not a restore -- it is the bug with a reassuring face, and counting it as one is how this
            # gate first passed a LampView that still warned at the player (BUG-169).
            HEALS = re.compile(r"=\s*[^;]*(GetComponent|GetComponentInChildren|Find\(|FindFixture|Camera\.main)")
            # only a restore in the method that MAKES the binding, or on load, counts -- and it must be the
            # assignment we are judging, not a look-up that happens to live in the same file
            if any(HEALS.search(st) for n, st in stmts if n in ("Awake", "Start", "OnEnable")): continue
            bad.append((p, typ, field, sorted(names)))

if bad:
    print("FAIL: a binding made while the scene is built is not saved with it, so it is null on Play:")
    for p, typ, field, where in bad:
        print(f"    {p}: {typ} {field}  (only assigned in {', '.join(where)})")
    print("    -> mark it [SerializeField], or find it again in Awake/Start.")
    sys.exit(1)
print("PASS  every component a view is handed is either saved with the scene or found again when it loads")
