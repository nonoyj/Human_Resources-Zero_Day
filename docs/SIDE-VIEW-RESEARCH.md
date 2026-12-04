# SIDE-VIEW REMODEL — research & decisions (v130.74)

This is the research you asked for: what a human looks like from the side,
how a side-view office reads at 960×540, and how the mystery suit with the
black face stays readable while walking.

## 1. The body, side-on

Measured from photo refs at 1:1 side profile:

| landmark | share of height | notes |
|---|---|---|
| head | 1/7.5 | ear centered, nose/chin form one front edge, not two |
| neck → shoulder | 1.5 heads below chin | shoulder line is FLAT side-on, not sloped — the suit makes it flat |
| chest → hip | 2.5 heads | suit jacket ends at hip line (not thigh — shorter = more legs = taller) |
| hip → knee | 2 heads | trousers hang straight, no taper — taper reads as cartoon |
| knee → foot | 2 heads | foot flat, 1 head long side-on (toe to heel) |
| arm | shoulder → elbow 1.5 heads, elbow → wrist 1.5 | elbow sits at hip line side-on |
| walk cycle | 4 key poses: contact / down / passing / up | 8 frames if mirrored left/right by flip, not repaint |

**What matters for pixel art:**
- Side-view head is an oval, 1.2× taller than wide. No front-face features: the black face is one solid void shape with a tiny ear notch — mystery without being a helmet.
- Suit = two tones: jacket (panel/steel) + trousers (indigo/charcoal). Shirt collar is one white pixel line at neck, tie is 2px dark line — enough to read ‘suit’ at 64px.
- Walking: head bobs 2px, arms swing opposite legs, leg that’s forward is straight, back leg bent. Side-on, the far leg is 1px behind (occlusion), not invisible.

## 2. The office, side-view 2D

Reference: Papers Please side-view offices + This War of Mine interiors — both do flat-wall side cutaways at 16:9.

| element | side-view rule | palette |
|---|---|---|
| walls | vertical rectangles, back wall flat, side walls at 90° with no perspective cheat | wall_1/2/3 |
| floor | single horizontal band, 48px thick, top edge = FloorRow | floor_0/1/2 + wood for desks |
| desks | side-view: rectangle + leg, monitor facing viewer (front-on even in side view) | wood_0-4, panel, scr |
| windows | back wall, above desk height, lit | glow_amber/teal + wall |
| elevator | right wall, double doors + frame, call button | panel2, line, glow |
| doors | end walls | panel2 + line |
| NPCs | same height as player, feet on same floor line, idle 2-frame breathe | same palette, warm eye strip for machines |

**Depth without perspective:** closer things overlap farther ones. Desks in front of back wall, player in front of desks. No isometric, no foreshortening — Terraria does this.

## 3. The mystery suit (black face)

Why black void, not shadow or mask:
- Shadow moves with light — this game’s light moves with player, face would flicker.
- Mask is a shape to read — adds noise. Void is absence: you look at suit + posture, not face.
- Suit says ‘employee’ — same as NPCs but darker, so player blends yet is recognizable when moving.

Implementation: face pixels = void (4,5,7) — darkest palette entry. No eyes, no mouth. Ear is one skin pixel notch at head side so head isn’t a perfect oval — subtle human shape without identity.

## 4. Elevator & room interaction (background swap)

Each room is full 960×540 art. Interaction zones:

- Room has 1-2 doors (left/right walls) + lift zone near right wall (88px doorway, amber-lit interior)
- Player in reach (18px) → strip verb changes: TALK (person), TAKE LIFT, GO DOWN, EXIT
- Act → floor changes, background key swaps (`sweep_desk_960x540` → `sweep_corridor_960x540` etc), walker X resets to entry side
- Camera follows: RoomW 960 → 480 travel per axis, window clamps at walls

## 5. Dialogue: bubble vs bar — bubble wins

One-sentence decision: bubble keeps eyes on the actor (you read WHO is talking by WHERE the bubble points), bar covers the desk and tells you nothing about who — and the walk’s only point is people.

- Bubble: white fill (paper), ink text, 1px line frame, tail pointing to speaker’s head, 2 lines max, typewriter 40ms/char
- Gate: bubble rect never off-screen, never covers speaker’s head, text fits in ≤52 columns

Sources: [1] Loomis figure side proportions, [2] Pixelolog side-view walk tutorial, [3] Terraria tile/character scale, [4] Papers Please office palette study
