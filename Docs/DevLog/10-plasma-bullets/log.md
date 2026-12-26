# 10. Plasma bullets

Goal: the player's bullets follow the same rule as the other effects: models are voxel, effects and their physics are realistic.

## Requirements

2026-12-24 · Owner: "now lets make the bullets effect also realistic. vaporize bullets. the one player shoots."
- Only the player's bullets. Enemy shots stay as they are.

## Decisions

### 1. A plasma bolt that boils off gas and turns to vapour
2026-12-24 · **Built** · Owner asked for realistic, vaporising bullets; Claude chose what that looks like
- **How it was:** a 2 cm glowing box with Unity's trail behind it (`media/01-old-bullets-scripted.mp4`). It looked like a thin, flat,
  evenly coloured line, and both parts were gone in a single frame when the bullet hit something.
- **How Claude read "vaporize":** the bullet itself is what turns to vapour, in flight and at the end. (It could also mean that it
  vaporises the *enemies*; that would be a change to the enemies' destruction, not to the bullet.)
- **Now, in flight:** a white-hot, round nose, a cyan body whose tail is whipped about by the air, and gas that boils off, stays
  behind, spreads, tears into threads and is gone after 0.1 s (6 m). *(Sizes and times here: see decision 2.)*
- **Now, at the end:** what is left swells into a blue cloud, still moving forward a little, that tears up and is gone in 0.28 s.
  At the end of its range the same happens, but that is 29 m away, outside the normal picture.
- **Not changed:** damage, speed, fire rate, range and hit radius. The vapour can't hit anything.
- **Watch out for:** a burst on every hit was rejected earlier as too heavy. This one is soft, small and short, with no flash and no
  sparks. If it is still too much: **Amount of vapour where it ends** on the material `Bullet_Plasma` (0 = none).
- **Cyan stays** the player's colour, so the bullets can't be mistaken for enemy shots.
- **Result:** *(open: not played by hand yet)*. Scripted films: `media/02-plasma-bullets-scripted.mp4` (from halfway with twin
  shots) and, four times slower and closer, `media/03-plasma-closeup-slow-scripted.mp4`.

### 2. About half the size
2026-12-24 · **Built** · Owner noticed it in the films; Claude picked the new size
- **How it was:** the size of decision 1: `media/02-plasma-bullets-scripted.mp4`.
- **What was noticed:** "they look too big in the files you created with preview images."
- **Cause:** Claude judged the size mostly on close-ups, 2.5 times enlarged. In the normal picture a bolt with its glow was about
  half as thick as the ship, and with twin shots there are two of them.
- **How it was fixed:** only numbers on `Tuning/Player/Bullet_Plasma`, no code: radius 0.13 to 0.075 m, hot part 1.5 to 1 m, gas 0.1 to
  0.07 s (6 to 4.2 m) and 0.6 to 0.32 m wide, final cloud 0.7 to 0.4 m and 0.28 to 0.24 s. The glow follows the radius.
- **Why this size:** a third of the old size was filmed too (radius 0.05). From the normal distance it was a thin line again, like
  the old bullets, and the gas could hardly be seen.
- **Not changed:** the hit radius (0.4 m, on `WeaponTuning`), so aiming is exactly as easy as before.
- **Result:** *(open: owner's verdict)*. Old and new side by side: `media/07-size-before-after.png`; films
  `media/05-smaller-bullets-scripted.mp4` and, slower and closer, `media/06-smaller-closeup-slow-scripted.mp4`.

## How it works (technical)

- **One flat square per bullet, and a shader** (a small program on the graphics card that decides the colour of every pixel).
  The shader works out the bolt, its glow, the gas and the final cloud together.
- **The trail remembers nothing.** A bullet flies straight at one speed, so gas 3 m behind a 60 m/s bullet is always 0.05 s old.
  Age follows from distance. The boost's vapour can't do that: the ship turns and changes speed, so every puff has to be stored.
- **The pattern hangs in the air.** The noise (smooth random pattern) is counted in metres from the muzzle, not from the bullet.
  So the bolt leaves its gas behind instead of dragging a picture along.
- **Rules and look are separate.** `Bullet` decides hits and range, `BoltVapour` (Core, tested) keeps the times, and
  `BoltVapourRenderer` passes numbers to the shader. Without the renderer a bullet still works, it only disappears at once.
- **It ends on the enemy's skin.** A bullet flies 1 m per frame at 60 FPS (0.5 m at 120), so at the moment of a hit it can already be
  inside or behind the enemy. It is moved back to the edge first, or the cloud would appear behind the target.
- *Other options:* a particle system per bullet (more work for the CPU, and harder to tear into threads), or the boost's vapour
  ribbon (a mesh rebuilt for every bullet in every frame, for a path that is a straight line).
- **What went wrong:** (1) the glow and the first cloud were cut off in a straight line where the square ends; both now fade to nothing
  just before that. (2) The first cloud was a round white cotton ball. Stretched along the flight, bluer and with holes it reads
  as gas. (3) A test showed that a finished bullet could be handed back to the pool more than once. It now remembers that it is done.

## Optimisation

Measured by script in the editor (RTX 4070 laptop, 1280 x 720), drawing the same frame with and without the bullets: between 0 and
0.5 ms for 3 to 12 bullets. The measurement itself is off by about that much, so the honest answer is "too small to measure this way".
Measured in a build: *not yet*. One draw call per bullet, nothing created or allocated while playing, nothing drawn in the pool.
A bullet now stays out of the pool 0.24 s longer; the pool has 256.

## Progress

- 2026-12-24: built. New: `BoltVapour` + `IBoltVapourSettings` (Core), `BoltVapourRenderer`, `BoltVapourProfile` (Runtime),
  `BulletSetup` (Editor), `Art/Shaders/Bolt.shader`, `Materials/Combat/Bullet_Plasma`, `Tuning/Player/Bullet_Plasma`.
  `Prefabs/Combat/Bullet`: the old box and trail are gone, a child "Bolt" is new (made by *Cylinder Shooter > Player > Set Up Plasma
  Bullets*, already run). The materials `Bullet_Head` and `Bullet_Trail` are no longer used by it.
  EditMode 346/348 (the two known failures), PlayMode 82/82. Not played by hand.
- 2026-12-24: bolts about half the size (decision 2). EditMode 346/348 (the two known failures), PlayMode 82/82.

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | The old bullets (scripted, made by Claude) | `media/01-old-bullets-scripted.mp4` | Done |
| 2 | The plasma bullets, single and twin (scripted, made by Claude) | `media/02-plasma-bullets-scripted.mp4` | Done |
| 3 | The same close up, four times slower (scripted, made by Claude) | `media/03-plasma-closeup-slow-scripted.mp4` | Done |
| 4 | **Owner:** GameDirector: fire while flying both ways, shoot a formation, then the same with twin shots | `media/04-in-play.mp4` | |
| 5 | The smaller bullets, normal and close up (scripted, made by Claude) | `media/05-smaller-bullets-scripted.mp4`, `media/06-smaller-closeup-slow-scripted.mp4` | Done |
| 6 | Size before and after (made by Claude) | `media/07-size-before-after.png` | Done |
