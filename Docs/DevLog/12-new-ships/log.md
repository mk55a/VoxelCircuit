# 12. New player ships

Goal: ships that fit the realistic effects: a triangular space fighter, and a second, green ship that is clunkier and slower.

## Requirements

2026-12-24 · Owner: "since the effects look and feel different, lets also redesign the ship. A fighter, space fighter, jet like triangular.
another ship which will have green traits, it is bit more clunkier and has slower move speed more like mandolorian one. give me ideas
of first of how it would look. We do not really need the blue glowy aspects. Lets think of styles that will work for it."
- "Mandalorian one" is the feeling (a heavy, worn working ship), not a model to copy: original designs only (project rule).

## Decisions

### 1. Which look
2026-12-24 · **Decided** · Claude made six rough voxel sketches, the owner chose Shard and Beetle
- **What the camera asks for:** the ship is seen from the side, and wings are seen on their edge. A triangle that only exists from above
  can't be seen, except while the ship rolls. So the triangle has to be in the side outline: a wedge with a tall tail.
- **Fighters** (`media/01-fighter-ideas.png`): **F1 Dart**, a clean delta jet; **F2 Shard**, a flat-sided stealth arrowhead; **F3 Swift**, a
  racer with a needle nose and twin tails.
- **Green ships** (`media/02-green-ship-ideas.png`): **G1 Toad**, a hunched gunboat with a brow and a chin cannon; **G2 Anvil**, a flying
  brick on four engine pods; **G3 Beetle**, a hauler under shell plates with cargo drums.
- **At game size** (`media/03-ideas-at-game-size.png`, with today's ship below them; lit by Blender, not by the game): the Shard
  almost disappears in front of the grey city. The white and green ones stand out without any glow.
- **Claude's pick:** Dart and Toad: the two simplest outlines, and the most different from each other.
- **Owner's choice:** "I like shard but make it little blue so it's visible across game colors. and beetle seems good for the other one,,
  but too green. It just need green streeks here and there."

### 2. The colours
2026-12-24 · **Decided** · asked for by the owner, shades proposed by Claude
- **How it was:** the Shard was dark grey, close to the city's own grey, so it disappeared. The Beetle was green all over.
- **Shard now:** blue in three brightnesses, one per flat side (light on top, darker on the flank, darkest below), with a pale line along
  the wing edge and fins. **S1** slate blue, **S2** a stronger blue.
- **Beetle now:** worn grey metal with green slashes over the plates, a green brow above the window and one green band on a drum.
  **B1** pale metal, **B2** dark metal.
- **Size:** both are now 2.9 m long (the sketches were 3.0 and 3.2 m; today's ship is 2.2 m).
- **Checked in the real game** (`media/06-in-the-real-game.png`): the models were put on the ship in a copy of the project, with the game's
  own shading and lights. All four can be seen in front of a dark building and in front of the sky.
- **Claude's pick:** S1 and B1. S1 is the "little blue" that was asked for and stays apart from the cyan bullets; B1 has the bigger
  difference to the grey city.
- **Owner's choice:** "shard dark blue / beetle, dark metal." S2 and B2 were built.

### 3. The same size as the first ship
2026-12-24 · **Decided** · asked for by the owner: "keep it same size, shouldn't require different ui sizing etc." · how: Claude
- **How it was:** the sketches were 2.9 m long, the first ship (Kestrel) is 2.2 m.
- **Now:** all three ships are 2.2 m long and 0.84 to 0.91 m high (Kestrel 0.9). The boost gauge, shield, hit area, camera and gun were not touched.
- **How:** smaller cubes, 7.6 cm instead of 10 cm. The chosen shapes stay cube for cube.
- **What it costs:** the cubes of the player's ship are a little smaller than those of the enemies.
- **Result:** `media/10-same-size.png`: same place inside the gauge, and the shock cone sits on each nose.

### 4. The Beetle flies like a heavy ship
2026-12-24 · **Built, to be tuned by playing** · "slower" asked for by the owner, numbers by Claude

| | Shard (and Kestrel) | Beetle |
|---|---|---|
| Top speed | 22 m/s | 16 m/s |
| Up and down | 12 m/s | 9 m/s |
| Drag (how fast it stops) | 3 | 2.2, so it glides on |
| Turning round | 0.15 s | 0.26 s |
| Leaning into a move | 35 degrees | 22 degrees |

- **Still open:** what the player gets for flying the slower ship, and how to choose a ship in the menu.
- **Result:** *(open: play it)*

### 5. The Beetle's own bullets and engine
2026-12-24 · **Built, not played by hand yet** · asked for by the owner, shapes and values by Claude
- **Asked for:** "for the beetle lets make green bullets, dark green ignition, instead ignition shape is also different, more heavy and
  cylindrical shaped."
- **How it was:** the Beetle had the Shard's cyan bullets and its pointed blue flame (`media/09-beetle.mp4`).
- **Bullets now:** green, the same size, speed and damage as before.
- **Flame now:** a thick, blunt column of dense dark green gas that rolls round slowly, with fire in the cracks and at the nozzle. It is twice
  as thick as the Shard's, streams back at about half the speed, and takes longer to grow and to die down.
- **The gas it leaves behind while boosting** is dark green too.
- **Tried first:** a brighter version. At full boost it turned pale mint and its end narrowed, so it was neither dark nor a cylinder.
- **Left cyan:** the boost gauge, the shock cone at the nose and the outline, because cyan is how the player finds what is theirs.
- **Result:** `media/12-beetle-green.mp4`, both engines side by side in `media/13-two-engines.png`.

## How it works (technical)

- **A new shader for the heavy flame** (`VoxelCircuit/Heavy Exhaust`). The Shard's flame only *adds* light to what is behind it, and dark green
  light added to a dark city is just faint. The heavy one also *covers* what is behind it (premultiplied blending: colour and cover are separate),
  which is what makes it look dense.
- **A cylinder on a flat square.** Every pixel works out where it would sit on the outside of a round column (`asin(height / radius)`). The gas
  pattern gets narrower towards the edges, as on a real pipe, the edges are darker, and the pattern turns slowly. No extra mesh.
- **Bullets are shared, their look isn't.** All ships use one pool (bullets that are made once and used again). The gun tells each bullet which look
  to wear when it fires; a bullet only changes its material when that is a different look from last time. *Other way:* a pool per ship, which would
  hold 256 more bullets that are never used.
- **Empty means "as on the prefab".** The Shard has no engine or bullets of its own in its design, so nothing about it changed.
- **One ship, three designs.** Everything that differs between ships is in one asset (`ShipDesign`: tuning, mesh, material, cubes, engine
  position, wing tips). The ship object in the scene stays the same, and `ShipLook` puts the design on it when the level starts.
  *Other way:* a prefab per ship. The camera, enemies, gauge and shield all refer to the ship in the scene, so every scene would need reconnecting
  for each ship. This way it is one field, and a ship panel in the menu can later fill in the same field.
- **Order.** `ShipController` builds its motor from the tuning in `Awake` (the first thing a component runs), so `ShipLook` has to be earlier:
  `[DefaultExecutionOrder(-50)]`.
- **Three blues on the Shard.** The game's shading has two flat bands of light. One single blue would look like a cut-out, so light top, darker
  flank and dark belly are painted into the model.
- **What went wrong:** the Beetle's first engine never reached its top speed: 13.3 m/s measured, 16 set. Drag limits the speed to
  thrust / drag, and 42 / 3 is only 14. Now it is 37 / 2.2 = 16.8, and 15.6 m/s was measured 1.3 s after the start. A test checks this for
  every ship.
- **Tests:** EditMode 371 of 373 (the two known failures), PlayMode 88 of 88. Frame time was not measured.

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1-3 | The sketches (made by Claude) | `media/01-...png` to `media/03-...png` | Done |
| 5, 6 | The new colours, as sketches and in the real game (made by Claude) | `media/05-...png`, `media/06-...png` | Done |
| 7-9 | Old ship, Shard and Beetle: the same flight with firing, boost, death and re-forming (filmed by script) | `media/07-kestrel.mp4`, `08-shard.mp4`, `09-beetle.mp4` | Done |
| 10 | All three at the same place in the gauge | `media/10-same-size.png` | Done |
| 4 | **Owner:** the old ship in real play (Ship Look > Design: `Ship_Kestrel`) | `media/04-old-ship-in-play.mp4` | |
| 12, 13 | The Beetle with green bullets and its heavy flame; both engines side by side (filmed by script) | `media/12-beetle-green.mp4`, `media/13-two-engines.png` | Done |
| 11 | **Owner:** the Shard, then the Beetle, in real play | `media/11-new-ships-in-play.mp4` | |
