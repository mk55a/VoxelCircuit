# 13. New enemy looks

Goal: enemies that belong in the same game as the new ships and the realistic effects.

## Requirements

2026-12-25 · Owner: "should we redesign the enemies as well ? if so to fit our new aesthetic lets find new looks for them."

## Decisions

### 1. Should they be redesigned, and in which style
2026-12-25 · **Open, the owner chooses** · asked by the owner, styles proposed by Claude
- **How it is today** (`media/01-enemies-today.png`): four of the five enemies are the same round pink pod with different sticks on it, so what tells
  them apart is thin and dark. Their pink is one flat shade, while the new ships have a light, a middle and a dark side. Their cubes are
  10 cm, the ships' 7.6 cm, so they look coarser.
- **Claude's answer:** yes, but only the looks. What they do, their size and their hit areas stay, so nothing has to be tuned again.
- **Kept on purpose:** hot pink (enemies are pink, the player is blue or green) and yellow lamps.
- **What the game asks of the shapes:** the Chaser drills round its nose and the Gunner turns all the way round, so both must look right from
  every side. A top and a belly would not work.
- **A, Splinters** (`media/02-splinters.png`): flat blades with pale edges. A dart, a crescent with a gun in it, a split crystal.
- **B, Hive** (`media/03-hive.png`): shell plates with orange between them. A larva with jaws, a fat hornet, a rolled-up shell.
- **C, Fragments** (`media/04-fragments.png`): loose pieces hanging round a bright core. A tip with plates behind it, a broken ring, a burst cube.
- **At game size** (`media/05-ideas-at-game-size.png`; lit by Blender, not by the game): A is the quickest to read. B turns into round blobs
  again, which is today's problem. C has the clearest Bomber, but its Chaser gets busy when there are many.
- **Claude's pick:** A for all, with C's Bomber: the one thing that is about to burst is the one that already looks burst.
- **Not drawn yet:** the Lancer and the Spitter. They follow once a style is chosen.
- **Owner's choice** (2026-12-25): "i llike bomber from fragment and gunner from hive. but chaser has to be redesgned. it caana be sleeker in
  the front like a ferrari in the front. but right now i like fragments for it. i also like bomber from hive, but i guess i will use it for a
  different enemy."
  - Bomber: C, Fragments. Gunner: B, Hive. Chaser: Fragments, with a new front (decision 2).
  - **Saved for a later enemy:** the Hive Bomber (the rolled-up shell). Its script is kept: `bomber_b` in `ArtSource/Ideas/enemy_styles.py`.

### 2. A Chaser with a sleek front
**Superseded 2026-12-25** by [log 15](../15-homing-chasers/log.md): the wedge, its roof and its roll are gone. The Chaser is now a homing drone.

2026-12-25 · **Open, the owner chooses** · asked for by the owner, shapes proposed by Claude
- **Asked for:** the front of a sports car, with the loose pieces of Fragments. Only the feeling of such a front: low, long and pointed. No real
  car's shape, lamps or badge (project rule).
- **The catch:** the Chaser drills round its nose. A car's front is flat with a top and a floor, so a drilling one would flicker.
- **K1, Comet:** a needle nose that is round, with four long plates in the nose's own line. Can keep drilling.
- **K2, Fender:** a slim nose between four floating fenders. Can keep drilling.
- **K3, Wedge:** a real low wedge with lamps, a cabin, loose rear pieces and a floating tail wing. It must stop drilling and stay upright when it turns.
- **Tried and dropped:** a first round with blunt noses, and a closed two-shell shape that had lost the loose pieces.
- **Pictures:** `media/07-sleek-chasers.png`; with the chosen Gunner and Bomber, `media/08-sleek-chasers-at-game-size.png`.
- **Claude's pick:** K3. It is what was asked for, and the only flat shape among round enemies, so it is the easiest to tell apart.
- **To check when building:** the sketches are 2.2 to 2.3 m long and today's Chaser is 1.8 m, so they need fitting to the formations. K3 is also
  lower than today's (0.76 m, was 1.3 m) while the hit area stays a 1 m circle: easy to shoot, but touching it could feel unfair.
- **Owner's choice** (2026-12-25): "Wedge".

### 3. All five as one family, in the real game
2026-12-25 · **Built, not played by hand yet** · Lancer and Spitter proposed by Claude
- **The idea that ties them together:** what bursts, rams or cuts is made of loose pieces round a bright core (Bomber, Chaser, Lancer). What
  shoots is a fat shell with a barrel (Gunner, Spitter). So the look tells you what an enemy does.
- **Lancer:** two loose blades on each side of a floating light; the beam leaves between them.
- **Spitter:** the Gunner's shell sitting down, on bent legs, with three ribbed barrels.
- **The Chaser no longer drills.** It keeps its roof up, rolls over in about a third of a second when it turns back, and leans 20 degrees so
  the camera sees its roof.
- **Fairer crash:** the ship now has to come within 0.65 m to crash into a Chaser (was 1 m), because the new one is low. Bullets still hit at 1 m.
- **Found in the real game, not in the sketches:** the Chaser looked almost white, because its leaning roof caught the cyan edge light (now less light
  pink, and a third of that edge light). Bombers in a row became one wall (now 1.3 m tall instead of 1.75 m).
- **Pictures:** `media/10-old-and-new-close-up.png` (old on top), `media/11-at-game-size.png` (old left), films `06` and `09`.
- **Owner's answer** (2026-12-25): "Put them in".
- **Result:** *(open: play it)*

### 4. A smaller Chaser
2026-12-25 · **Built** · asked for by the owner, 13% chosen by Claude
- **How it was:** 1.67 m long, with a 0.65 m crash distance (left in `media/13-smaller-chaser.png`).
- **What was noticed:** "chaser looks nice,, but the thing is they are chasers. so i think they can slightly smaller maaybe 15 percent or 10 percent
  smaller, so they actually look like they can easily chaange directions."
- **Now:** 1.45 m long, 13% smaller, and the crash distance is 0.57 m, smaller by the same amount. Bullets still hit at 1 m.
- **How:** its cubes are 6.6 cm instead of 7.6 cm, so the shape stays the same cube for cube. *Other way:* drawing it again with fewer cubes, which would
  have cost the pointed nose. Scaling the prefab was not used, because then a model's size would depend on two places.
- **Not changed:** how it flies. It still turns in a circle of about 4 m radius (speed 7 m/s, turn speed 100 degrees per second).
  Claude offered a faster turn (130 degrees per second, 3.1 m); the owner chose to keep it (2026-12-25).
- **Seen in the film:** Chasers in a line no longer touch each other.
- **Result in play:** *(open)*

## How it works (technical)

- **The sketches are cube lists made by a script**, like the ships, so a chosen one becomes the real model without drawing it again.
- **Smaller cubes mean more cubes**, in the first sketches:

| Cubes | Today | A | B | C |
|---|---|---|---|---|
| Chaser | 422 | 561 | 1269 | 950 |
| Gunner | 1055 | 2008 | 2878 | 2117 |
| Bomber | 1243 | 1221 | 2817 | 4429 |

- **Corrected (2026-12-25):** Claude first wrote that every cube costs debris (the bits that fly off) and that the models had to be hollowed out. That was
  wrong: a kill never throws more than 120 pieces, whatever the model (`Max Pieces`), and cubes nobody can see are never drawn. What does cost is the
  number of cube sides that are drawn:

| Sides drawn | Old | New |
|---|---|---|
| Chaser | 546 | 1304 |
| Bomber | 1150 | 2142 |
| Gunner | 970 | 2058 |
| Lancer | 1138 | 2240 |
| Spitter | 1226 | 1910 |

  About twice as many. That should be little for a graphics card, but it has not been measured yet.
- **A Chaser flying left was always upside down.** Its "up" was worked out from its direction, which turns the model over when the direction turns round.
  Nobody could see it, because it drilled. Now "up" always points up, and since the materialising effect reads the same value, it is right too.
- **Turning over without a jump:** the Chaser itself flips in one frame when it passes straight up or down. A small part (`ChaserRoll`) turns the
  model back by the same half turn and lets it follow. *Other way:* smoothing the Chaser itself, which would have made where it points wrong for a moment.
- **Tests for the models:** they check that a Chaser fits between its neighbours, a row of Bombers leaves gaps, feet touch the ring, the beam doesn't
  cut the blades and the Gunner is the same upside down. A model that breaks a rule of the game now fails a test.
- **Same file names as before**, so every prefab, material and level keeps its connections.


## Optimisation

*(nothing measured yet; measure a kill of a full formation before and after)*

## Progress

- 2026-12-25: today's enemies compared with the new ships; nine sketches in three styles. Nothing in the game has changed.
- 2026-12-25: Gunner and Bomber chosen, Hive Bomber kept for later, three sleek Chasers sketched.
- 2026-12-25: all five made and put on the real enemies in a copy. EditMode 380 of 382 (the two known failures), PlayMode 92 of 92. Frame time not measured.
- 2026-12-25: put into the project; the same tests give the same result there.

## Shots

| # | Shot | File | Done |
|---|---|---|---|
| 01 | Today's five enemies | `media/01-enemies-today.png` | Done |
| 02-04 | The three styles | `media/02-splinters.png`, `03-hive.png`, `04-fragments.png` | Done |
| 05 | The styles at game size | `media/05-ideas-at-game-size.png` | Done |
| 06 | The old enemies in the game (filmed by script) | `media/06-old-enemies.mp4` | Done |
| 07, 08 | The sleek Chasers, close up and at game size | `media/07-sleek-chasers.png`, `08-sleek-chasers-at-game-size.png` | Done |
| 09 | The new enemies in the game, same script | `media/09-new-enemies.mp4` | Done |
| 10, 11 | Old and new, close up and at game size | `media/10-old-and-new-close-up.png`, `11-at-game-size.png` | Done |
| 13 | The Chaser before (left) and 13% smaller (right) | `media/13-smaller-chaser.png` | Done |
| 12 | **Owner:** a normal run with the new enemies, 30 s | `media/12-new-enemies-in-play.mp4` | To do |
