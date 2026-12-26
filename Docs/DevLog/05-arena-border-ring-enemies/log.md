# 05. Arena border and the ring enemies

Goal: show the player where the flight area ends, without making the arena feel small, and give new enemies a place
to stand that makes sense in the world.

## Requirements

2026-12-21 · Owner
- A new enemy at the **base** that shoots a **constant laser upwards**: a line the player can't cross, but other
  enemies can. It needs a name.
- A base to stand on: "can we put a 3d RING PLATFORM around the city, where these can spawn? but also it has to make
  sense, why it is there, and fills in with the game logic."
- A second enemy, at the bottom **or** the top, that fires **1-3 projectiles** at the same time at different angles.
  They fly straight, challenge the player to evade, and fade away after a distance.

2026-12-22 · Owner
- **Borders for the player's movement**, at the top and the bottom, that fit this game's look.
- Not constraining: "the feel of the player being the sole saviour, and the city middle of nowhere, the vastness gets
  restricted by barrier rings."

## Decisions

### 1. Two matching barrier rings, or a maglev line
2026-12-22 · **Rejected** · Proposed by Claude (mock-up `media/02-ring-options-superseded.png`).
Owner: the matching top ring makes the game "feel very small and constraining"; the maglev line has nothing on top, so
it "feels incomplete".

### 2. A solid base, an open sky: beacons and a hidden field
2026-12-22 · **Accepted** · Owner asked for the borders and gave the reasons; Claude proposed four top borders
(`media/03-top-border-options.png`); owner chose **4, beacons + field**.
- **Bottom:** one heavy ring on tall legs. In the world, it is the machine that projects the barrier round the city.
- **Top:** no ring. Small hovering **beacons** about 12 m apart with a faint dotted line mark where the barrier runs
  out. Flying close lights up a patch of the **field** over the ship.
- **Colour:** cool white. Amber was tried first and read as lit windows; cyan is the player, magenta the enemies.
- **Why not the others:** 1 (dissolving edge) is always busy near the score; 2 (beacons only) doesn't react; 3 (field
  only) shows the limit only once you reach it.
- **Result:**

### 3. The Lancer looks like a fork
2026-12-22 · **Accepted** · Claude proposed two looks (`media/01-enemy-concepts.png`); owner chose **Fork**: two prongs
that hold the beam. The names **Lancer** (laser) and **Spitter** (projectiles) are Claude's; the owner was told they
would be used unless they said otherwise, and didn't object.

### 4. How the Lancer plays
2026-12-22 · **Accepted as starting values, to be judged in play** · Beam and "enemies can cross, the player can't":
owner. The rest: Claude.
- **Stands on the base ring only**, never moves. The ship can fire only sideways, so you must fly low to hit it.
- **3 hits**, and it flashes white on the ones it survives (the first enemy that needs more than one).
- **Warning first:** within 30 m it blinks a thin harmless line for 1 s, then the beam fires and stays on until the
  Lancer is destroyed. At cruising speed (22 m/s) the beam fires about 8 m in front of you; a boost slips past in time.
- **Arrives 45 m away**, outside its own wake range, so you always see it charge. *(Superseded by dev log 06, decision 2:
  just off-screen like the others. It still blinks for 1 s before it fires.)*
- The beam takes a life and isn't used up. An invulnerable ship passes through. The shockwave destroys Lancers.
- At most **2 alive**; 6 credits each; 150 points.
- **Dropped:** ring lamps turning magenta where an enemy is about to appear. It arrives off-screen, so there is nothing to see.
- **Result:**

### 5. The Spitter
2026-12-22 · **Partly superseded by decision 9** (when it fires, number of shots, speed) · Three shots at different angles, straight, fading,
bottom or top: owner. The rest: Claude. The owner asked for it before having judged the Lancer in play.
- **1 hit.** Three fixed barrels, 38 degrees apart, so you can read where the shots will go.
- **1 to 3 shots** per volley (1 = middle, 2 = the outer two, 3 = all). They grow at the barrels for 0.7 s, then fly.
  Destroying it while they grow removes them. 1.4 s rest between volleys. It starts when you are within 22 m.
- Shots fly 9 m/s for 12 m, break into cells over the last 2.5 m and are harmless from there.
- It stands on the ring, or **hangs from a beacon** when the director picks the upper lane.
- At most 4 alive, 3 credits, 100 points.
- **Result:**

### 6. Enemy shots are one shared system
2026-12-22 · **Accepted** · Owner: other enemy types will use the Spitter's projectiles later. The shot, its pool and
its flight settings (`EnemyShotProfile`) know nothing about the Spitter; any enemy can take one from the pool.

### 7. Colours: the shots and the Lancer's beam
2026-12-22 · **Open** · Owner: the projectiles need their own colour so they stand out, and asked if the beam's colour
is really nice.
- **Shots:** Claude proposed green, orange or red (`media/15` to `17`) and built green: orange is lost against the lit
  windows. Owner hasn't confirmed it.
- **Beam:** Claude found the first version's core flat and greyish, and its pink the same as the Chasers'. Two
  alternatives with a thin white-hot core and a stepped glow: pink or red (`media/18`). Owner to choose.

### 8. Camera FOV and flying height wait for the tuning pass
2026-12-22 · **Accepted** · Owner: both will be adjusted later for more fun, so the Chaser's vertical line stays at a
maximum of 20 although at most 7 fit in today's arena (bigger ones are dropped).

### 9. Enemy shots are obstacles, not attacks
2026-12-22 · **Accepted** · Owner: "My intention is the projectiles become obstacle for player traversing, not killing
them [...] since they are slow, they will basically be off target, but during their lifetime, player movement is
restricted because of them. That's the real goal."
- **Spitter:** fires 3, again and again, from the moment it spawns until it dies (owner). It no longer waits for the
  player. One volley every 2.1 s (Claude's starting value).
- **Slower shots** (owner): 9 to 4 m/s, so a Spitter's shot is in the way for 3 s instead of 1.3 s (values: Claude).
- **Result:**

### 10. The Gunner: aims at the player and fires bursts
2026-12-22 · **Accepted as starting values, to be judged in play** · An enemy that looks at the player and bursts slow
shots at it: owner. The rest: Claude, including using the name **Gunner** (already in the backlog as the first
multi-hit enemy) and that it flies.
- It drifts slowly towards the player with a slow bob, alone or in pairs, and turns at most 120 degrees per second.
- Bursts of 3 with 0.6 s warning. It keeps turning during a burst, so the shots spread along the player's path.
- 2 hits. At most 3 alive, 4 credits, 150 points. Its shots fly 18 m, so they last 4.5 s.
- First version: drifting at 3 m/s it nearly kept up with its own 4 m/s shots, and the burst bunched into one blob
  (seen in a photo from the test level). Now 1.5 m/s and 0.8 s between shots: about 2 m apart (calculated, not seen in a photo yet).
- **Result:**

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **The ring is decided first, then baked.** `ArenaRingLayout` is plain maths that lists every block; an editor tool turns
  the list into meshes and saves them. Nothing is built while the game runs, and the same seed (start number for the
  random choices) always gives the same ring. Dev log 08 reuses this list to know where debris can land.
- **24 arcs instead of one mesh:** Unity skips whole objects that are off screen (culling). One big ring is always partly
  on screen, so it would always be drawn completely.
- **The field is drawn by a shader on one strip.** The ship's angle and closeness are sent to it, and each pixel works out
  which cell it is in and how bright that cell is. The cells aren't objects. A whole number of cells fits round the ring,
  so there is no cut cell where the circle closes.
- **Shared behaviour in one base class** (`PooledEnemy`, the Template Method pattern: the base class runs the steps, each
  enemy fills in its own). Place, health, pooling and being hit are written once; a new enemy adds how it attacks and
  which way it faces. It came with the third enemy, when it was clear what they really share.
- **Shots are pooled** (made at the start and reused, 64 of them), because making and destroying objects during play causes
  hitches. A shot returns itself when it is switched off, whatever the reason, so none can be lost.
- **Swept contact for the beam:** the ship flies 22 m/s and the beam is thin, so checking only where the ship is could skip
  right over it. The check uses the ship's whole path of the frame. It is done on the cylinder rolled out flat, where an
  upright beam is just a line.
- **A shot is a hazard like any other** (`IProjectileHazard`), so the player's contact check covers it without new code,
  while stages know not to count it as a living enemy.
- **What went wrong, and the lesson:** the lamps stayed dark, because Unity removes a material's glow when its lighting
  flag says nothing glows. Settings made by code can be undone by Unity, so the result has to be looked at, not assumed.

## Optimisation

Design targets, not measured yet: the ring is baked into 24 arcs so the camera skips the ones out of view; ring and
beacons share one material; the field is one strip whose far side is never drawn; no shadows; nothing is created while
the game runs. Measured in a build: *not yet*.

## Progress

- 2026-12-22: concepts made in Blender at the game's real sizes (`Docs/Design/RingEnemies/`).
- 2026-12-22: **border built** in code: ring layout, beacon model, field shader, setup menu, tests. Tested in
  copies of the project, because the owner had the real one open: EditMode 265/267 (the two known failures), PlayMode 54/54.
  - First photos through the game camera: ring and beacons nearly black, lamps not glowing. Unity had removed the
    material's emission keyword because of its lighting flag; it now matches the city's materials, and the steel is lighter
    (`media/08` to `10`, taken in the copy).
  - A spawner test from the week before failed on its first run: it expected groups hidden from the boost view to be off
    the left of the screen, but distance hides them. The test was corrected, not the spawner.
  - Mesh size: 40,780 vertices for ring and beacons together.
- 2026-12-22: **Lancer built** in code: model, warm-up and beam logic, beam shader, hit flash, spawning on the ring, setup
  menu, tests. Tested in copies: EditMode 273/275 (the two known failures), PlayMode 57/57. In a copy of GameDirector in
  Play mode it spawned on the deck, charged, fired, died after 3 hits, was reused from the pool, and the director bought
  2 by itself in 25 s of the peak stage.
  - The beam's core was nearly white at first and looked like the ship's colour; it is now a hot pink-white.
  - Found on the way: the Level Debugger's "Ignore the stage's enemy list" switch did nothing. Fixed, with a test.
  - Not played by hand; frame time not measured in a build.
- 2026-12-22: **Spitter built** in code: model, volley logic, shots and their pool, shader, hanging from beacons, setup
  menu, tests. What it shares with the Lancer moved into one base class (`MountedEnemy`). Tested in copies: EditMode
  279/281 (the two known failures), PlayMode 61/61. In the real level, with the test ship flying high for 30 s, the
  director placed Spitters under beacons and they fired; no shot had to be created while playing.
  - A Spitter or Lancer out of range just waits, and still counts towards the director's limits.
  - Not played by hand; frame time not measured in a build.
- 2026-12-22: **Spitter changed and Gunner built.** `PooledEnemy` now holds what every enemy of this family shares;
  `MountedEnemy` adds only standing on the border. Tested in copies: EditMode 282/284 (the two known failures), PlayMode
  63/63. In the real level, 25 to 40 s of the peak stage: up to 28 shots alive, 2 to 4 on screen on average, none
  created while playing. The test ship flew a fixed path without dodging and was never touched by a shot.
  - Not played by hand; frame time not measured in a build.

## Shots

| Shot | Shows | File | Done |
|---|---|---|---|
| Mock-ups | The options that were weighed | `media/01` to `05` | yes |
| First look | The border in GameDirector: resting, field lit, from far away (test copy) | `media/08` to `10` | yes |
| **Before** | GameDirector without borders: fly to the top and bottom limits (record **before** adding the border) | `media/06-before-border.mp4` | no |
| After | The same flight with the border: the field lighting up at the top, the base ring at the bottom | `media/07-border.mp4` | no |
| Lancer stills | Firing with Chasers flying through; asleep, warning, growing, hit flash (test copy) | `media/11`, `media/12` | yes |
| **Before the Lancer** | GameDirector's peak stage without it, about 20 s | `media/13-before-lancer.mp4` | no |
| Lancer in play | It charges and fires, the way past is flying low and shooting it, Chasers cross the beam | `media/14-lancer.mp4` | no |
| Colour options | Spitter shots in green, orange, red; three beams side by side (test copy) | `media/15` to `18` | yes |
| **Before the Spitter** | The peak stage with Lancers only, about 20 s | `media/19-before-spitter.mp4` | no |
| Spitter in play | Shots growing at the barrels, dodging through a gap, one hanging from a beacon | `media/20-spitter.mp4` | no |
| Stills | A Gunner among Chasers; a Spitter's slow shots in the way (test copy) | `media/21`, `media/24` | yes |
| **Before the slow shots** | A Spitter with the fast shots (9 m/s), only possible before Unity takes in the new values | `media/22-before-slow-shots.mp4` | no |
| Gunner in play | It turns to follow the ship; a burst closing off a way out | `media/23-gunner.mp4` | no |
