# 15. Homing Chasers

Goal: the Chaser looks and moves like a homing drone, not like a ship with a pilot.

## Requirements

2026-12-25 · Owner
- "It looks like it has a cockpit,, the black section, for pilots, which is determining the top side. we don't need that."
- It "feels bit clunky because of it's lllength and width."
- "Chasers are like missiles, homing missiles, but they do look like aa ship. Or you can just say they are drone like."
- "in our new model we do not have adjust the ships top,, just the front direction changes towards player."
- Log it as a design change: a snapshot and a film of the old model, then the same of the final new one.

## How it was, and the cause

- The Chaser was drawn as a sports-car wedge (log 13): black cabin on top, tail wing, flat floor. That gives it a **roof**.
- A thing with a roof looks wrong upside down. So each time it turned back, `ChaserRoll` had to roll it over, and it leaned to show the roof.
  The player sees two movements, turning and rolling, where a missile only has one.
- Size: 1.45 m long, 0.99 m wide, 0.66 m high, 1290 cubes.
- `media/01-old-model.png`, `media/02-old-movement.mp4` (left: the game, right: close to one Chaser). Model and code: git commit `bd53d77`.

## Decisions

### 1. No top: the same from all four sides
2026-12-25 · **Decided** · Owner (no top side, only the front points at the player). How: Claude
- The body is round and has four fins, or four plates, so there is no wrong way up. Rolling over and leaning are no longer needed.
- It stays in the family of log 13: what rams the player is loose pieces round a bright core.

### 2. Which shape
2026-12-25 · **D3 Spearhead, built** · chosen by the owner from four sketches by Claude, `media/03-options.png`, `media/04-options-game-size.png`

| | Idea | Length x width (m) | Cubes |
|---|---|---|---|
| Now | Sports-car wedge | 1.45 x 0.99 | 1290 |
| D1 Needle | Slim homing dart: long point, bright collar, four loose fins | 1.39 x 0.73 (body about 0.33) | 288 |
| D2 Seeker | Drone with a round lamp as an eye, held by four jaws | 1.25 x 0.59 | 453 |
| D3 Spearhead | Four loose blades that close to a point round a burning core | 1.32 x 0.73 | 294 |
| D4 Shuttle | Short cone, a gap of light, a ring of four plates that steers it | 1.19 x 0.59 | 296 |

- Claude's pick was D1, because its point shows most clearly where it is heading. The owner chose **D3 Spearhead**.
- **Result:** the model in the game is the sketch, cube for cube: 1.32 m long, 0.73 m across. 294 cubes instead of 1290, and 830 drawn cube sides instead of
  1304. Film of the same flight: `media/06-new-movement.mp4`, close-ups next to each other in `media/08-before-and-after.mp4`. In play: *(open)*

### 3. Show the burning core?
2026-12-25 · **Yes, built** · noticed and proposed by Claude, decided by the owner ("Show the core")
- The camera sees the Chaser exactly from the side, so the nearest blade hides most of the core.
- The model is turned 45 degrees round its nose, once and for good, so that the camera looks between two blades. It still has no top and
  still only turns its nose. `media/07-core-hidden-or-shown.png` (A before, B turned).
- **Result:** the core can be seen at game size: `media/10-final-model.png`, `media/11-final-movement.mp4`. In play: *(open)*

### 4. A Chaser that looks alive
2026-12-25 · **Falcon with movement 3, built** · asked for and chosen by the owner, movement and shapes proposed by Claude. Replaces the Spearhead
(decisions 2 and 3); its idea stays: no top, only the nose turns
- **Noticed by the owner** after decisions 2 and 3: "still doesn't look good. something about it, it moves as if it's coded. Not alive and chasing the
  player. the model doesn't help too". Other shapes are allowed. The idea stays a drone: "Even drone has features of being alive becuase they are
  controlled by human."
- **The cause:** the movement *is* one short formula. Always exactly 7 m/s, always at most 100 degrees per second, no reaction time, the nose always exactly
  in the direction of flight, all Chasers alike. And the model is one stiff piece, so nothing on it can react.
- **Prototype, only in a copy of the game** (same scripted ship movement for all, 8 s each):

| Movement | What it does | Speed (average, slowest to fastest) |
|---|---|---|
| 1 Now | The formula above | 7.0 m/s, 7.0 to 7.0 |
| 2 Pilot | Sees the ship 0.14 to 0.34 s late, aims a little ahead of it, brakes for turns, drifts past, speeds up when it has a clear run, small unsteady hands. Every pilot has their own reaction, speed and favourite side | 7.5 to 7.9 m/s, 0.2 to 12.3 |
| 3 Pilot with a lunge | The same, and when it is close it pulls back and trembles for 0.4 s, then darts straight at where you were. If it misses, it has to brake and look for you again | 7.8 to 7.9 m/s, 0.1 to 17.7 |

| Shape | What moves on it |
|---|---|
| Watcher | A quad drone: an eyeball floating in a ring. The eye follows you, the body tilts into its flight, the engine pods turn |
| Hound | A head with one eye; three loose pieces trail behind it and swing round in turns |
| Falcon | A racing drone: four fins on hinges, folded when it sprints, spread wide when it brakes |

- `media/12-three-movements.mp4`, `media/13-three-drones.mp4`, `media/14-three-drones-lunging.mp4`, `media/15-three-drones-frames.png`.
- **Claude's pick:** Falcon with movement 3. Its spreading fins can still be read at game size, and it still has no top. The Watcher is the most drone-like, but
  looks darker and smaller from far away. The Hound is the most alive, but long, and long was the complaint about the old one.
- **Result:** in the game, `media/16-falcon-model.png`, `media/17-falcon-movement.mp4`, next to the wedge in `media/18-wedge-and-falcon.mp4`. How hard it is
  to dodge, and whether it feels alive in play: *(open)*
- **To tune:** everything is on `Tuning/Enemies/ChaserTuning` (*Pilot* and *Lunge*) and `Tuning/Enemies/ChaserFins`. The first three to try when it is
  too hard: *Lunge Warning* up, *Lunge Speed* down, *Reaction* up. *Lunge Range* 0 switches the lunge off.
- **Speed is now 8.2 m/s instead of 7**, because that is what the chosen film showed: it brakes so often that the average was 7.8.

### 5. They take turns to lunge
2026-12-25 · **Built** · noticed and decided by Claude, the owner can change it
- **Noticed in the first film of the real game:** all five Chasers lunged at the same moment. That can't be dodged, and it looks coded again.
- At most **2** pull back or dart at once (*Lunges At Once*), the others wait for their turn. In the same scripted flight there were still 10 lunges.

## How it works (technical)

**The Falcon (decisions 4 and 5)**
- **`DronePilot`** (Core, plain C#, tested) replaces `ChaserSteering`. It decides a speed and direction it *wants*; the drone only gets there bit by bit. That
  gap is the drifting and overshooting. Each Chaser gets five random numbers when it breaks out of its formation: pace, reaction, grip, side, patience.
- **Seeing late, cheaply:** nothing remembers where the ship has been. Each pilot has a "seen" position that slides towards the real one. How far it trails
  behind also tells how fast the ship flies (distance divided by the delay), so aiming ahead costs nothing extra.
- **The lunge can't be corrected:** its direction is fixed when the warning ends. That is what makes it fair: move during the warning or right after it.
- **`DampedSpring`** (Core): the nose and the fins swing a little past their goal and settle. It uses the exact formula, so it looks the same at 30 and at 120
  frames per second, and a long frame can't make it explode.
- **The fins only show it.** `DroneFins` reads "braking" and "about to lunge" from the pilot and moves four hinges. The pilot doesn't know it has fins, so other
  drones can use either half.
- **A model in five pieces:** the debris file holds the cubes of all of them with the fins folded. The materialising effect is baked from the pieces
  (`VoxelParts`), because cubes on a tilted fin are tilted too. A test checks that prefab, debris and effect agree.
- **What it costs**, 100 Chasers at once, measured in the editor, not in a build: scripts 0.8 ms per frame (the Spearhead 0.4). Drawing them came out at about 0.4 ms
  in the steadier of two rounds (the Spearhead 0.3), close to the measuring noise. A frame may take 8.3 ms.

**The Spearhead (decisions 1 to 3), before that**
- **Only the nose turns.** The Chaser already worked out the direction of its nose. The rest was there for the roof and is gone: a check that swapped top and
  bottom when flying left, `ChaserRoll` (rolling over and leaning), `UprightRoll` (its maths) and two values on `ChaserTuning` (*Lean*, *Roll Rate*).
- **Shape and paint are the same from all four sides.** If only the top blade were lighter, you would see it fly upside down to the left. A test turns the
  model a quarter turn and compares every cube and its colour, so a later repaint can't quietly bring a top back.
- **Another test** lets a Chaser turn back and checks every frame that it turns no further than its turn speed allows, and that the same side stays
  towards the camera: nothing flips.
- **Not changed:** speed, turn speed, hit and contact radius, the distance to each other (log 14).
- **The 45 degrees are one value on the prefab** (the model inside `Chaser`, Rotation Z), not code. The debris uses the model's own rotation, so it follows by
  itself. The materialising effect is baked with that rotation in it. Without a new bake, the Chaser would jump 45 degrees at the moment it finishes
  forming. A test compares the baked cubes with the prefab.
- **The materialising effect** is baked from the model, so it was baked again (*Cylinder Shooter > Enemies > Set Up Enemy Looks*).

## Progress

- 2026-12-25: old model and movement captured, four shapes sketched. The game is unchanged so far.
- 2026-12-25: Spearhead chosen and built, the roll removed. EditMode 385 of 387 (the two known failures), PlayMode 90 of 90. Frame time not measured.
- 2026-12-25: model turned 45 degrees, effect baked again. EditMode 386 of 388 (the same two), PlayMode 90 of 90.
- 2026-12-25: the owner: it still moves as if coded. Three movements and three drones with moving parts prototyped and filmed in a copy.
- 2026-12-25: Falcon with the lunge chosen and built, then taking turns added. EditMode 382 of 383 (the one known failure; the other one was an outdated test, now
  replaced), PlayMode 92 of 92.

## Shots

| # | Shot | File | Done |
|---|---|---|---|
| 01 | Old model: side, three-quarter, front (render) | `media/01-old-model.png` | Done |
| 02 | Old movement: chasing, turning back, rolling over (by script) | `media/02-old-movement.mp4` | Done |
| 03, 04 | The four options, close and at game size (renders) | `media/03-options.png`, `media/04-options-game-size.png` | Done |
| 05 | New model before the 45 degree turn, same views as 01 | `media/05-new-model.png` | Done |
| 06 | New movement before the 45 degree turn, same flight as 02 | `media/06-new-movement.mp4` | Done |
| 07 | Core hidden (A) or shown (B), renders | `media/07-core-hidden-or-shown.png` | Done |
| 08 | Close-ups of 02 and 06 next to each other | `media/08-before-and-after.mp4` | Done |
| 10 | Final model, same views as 01 | `media/10-final-model.png` | Done |
| 11 | Final movement, same ship movement as 02 (the Chasers happened to come from the other side) | `media/11-final-movement.mp4` | Done |
| 12 | Movement: now, pilot, pilot with a lunge (prototype) | `media/12-three-movements.mp4` | Done |
| 13, 14 | The three drones, without and with the lunge (prototype) | `media/13-three-drones.mp4`, `media/14-three-drones-lunging.mp4` | Done |
| 15 | Close-up frames: Watcher, Hound, Falcon | `media/15-three-drones-frames.png` | Done |
| 16 | Falcon model, fins folded and open (render) | `media/16-falcon-model.png` | Done |
| 17 | Falcon in the game (by script) | `media/17-falcon-movement.mp4` | Done |
| 18 | Wedge and Falcon next to each other, same ship movement | `media/18-wedge-and-falcon.mp4` | Done |
| 09 | **Owner:** Falcons after you in play, 15 s: let one pull back, dodge its lunge, turn back a few times | `media/09-in-play.mp4` | To do |
