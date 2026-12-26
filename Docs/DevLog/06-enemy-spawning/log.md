# 06. Enemy spawning: closer, from both sides, and visible

Goal: enemies close in on the player from both directions, and the player can see them arrive.

## Requirements

2026-12-22 · Owner
- Enemies "often spawn very far away and towards one side. Not always at both sides, the challenge should be both sides."
- Why it matters: "The boost we have is to escape tight places when player is crowded with enemies from both directions."
- Spawn **closer, on both sides**. Just off-screen is fine, also when the player then moves a little and it is on screen.
- Spawning itself should be seen: **voxel particles coming together** where the enemy spawns, "in a small contained
  radius only, the particles do not fly in from far".
- Meanwhile the enemy **can't be interacted with and doesn't move**. Once it is formed, its behaviour and attack start.
  In a formation, each enemy does this. It may happen off-screen too.
- "What's the effect/state called?" A **spawn-in** or **materialise** effect. Its job is to be a **telegraph** (a warning
  that something is about to happen). In the code: *Spawn In*; the state: *forming*.

## How it was, and what we noticed

How a group was placed: pick left or right, search outward from the screen edge until **every** member was hidden, then
push it further out in steps until its centre was 12 m from every other group's centre. It was active at once.

What Claude found in the code after the owner's report:

1. **One side could win for ever.** Without pincers (enemies closing a lane from both ends), a lane kept its side for 6 s,
   and *every new group renewed those 6 s*. Groups come faster than that, so the side never changed. Only the Peak stage
   allows pincers.
2. **Otherwise the side was a coin toss** with no memory, so long runs on one side were normal.
3. **Crowding pushed groups away** by up to 96 m, because it compared centres, not the space groups really take up.
4. **During a boost** the view is wider and no place counted as hidden, so groups went to the 102 m rule (see decision 24
   of the game director case study).
5. **Lancer, Spitter and Gunner** arrived 35 to 45 m away on purpose (Claude's own starting values).
6. **The ship is three times as fast as a formation** (22 against 7 m/s), so anything behind it is soon left behind.

2026-12-22, after the first version · Owner
- "If it's a formation, let it be like each single one loads one after the other, the entire formation/last enemy spawns
  then the formation moves. If individual, keep it like it already is."

## Decisions

### 1. The side with less pressure gets the next group
2026-12-22 · **Accepted, built, not judged in play** · Problem and direction: Owner. Rule: Claude.
- The director remembers what it sent to each side (in credits, fading over 12 s) and sends 85% of groups to the side
  that has had less; the rest are a coin toss, so it can't be predicted. On the level: *Side Balance*, *Side Memory*.
- **A way out stays:** when pincers aren't allowed, a group whose lane was just entered from the opposite side takes
  **another lane**. Before, it changed side instead, which was cause 1.
- **Result:** (measured) see the table below. (Played)

### 2. Just off the normal screen, never far away
2026-12-22 · **Accepted, built, not judged in play** · Owner: closer, just off-screen. The rest: Claude.
- The **nearest** member is 1 m past the edge of the normal screen, and never closer than 15 m to the ship. The edge is
  calculated from the camera, not searched for, and the boost view is ignored: during a boost a group may form on screen,
  which is fine now that forming is a warning.
- If another group is in the way: other heights first, then at most 10 m further out, then **wait**. Groups are compared
  by the space they take up, with 2.5 m between them.
- Lancer, Spitter and Gunner now arrive just off-screen like the others. Entries *At Distance* still exist for later.
- Settings: `Tuning/Director/SpawnPlacement`. Removed: *Viewport Margin*, *Hide From Boost View*, *Hidden Beyond
  Distance*, *Search Steps*, *Group Spacing*.
- **Trade-off:** in a busy Peak the director sometimes waits for room (12% of the time in the measurement).
- **Result:**

### 3. Enemies materialise before they wake up
2026-12-22 · **Accepted; the timing of formations is superseded by decision 5** · Owner: the effect and its rules. How: Claude.
- The enemy's own cubes start in a ball of up to 1.9 m around it, glowing, swirl into place, and the model flashes when it
  is complete. 0.7 s per enemy; in a group they start one after another over 0.3 s.
- **The whole group wakes up together** when the last one has formed, so a formation never flies off half built.
- **How it is harmless:** the real enemy stays switched off in the pool, and only a picture of it is drawn. No enemy
  needs a "harmless" mode that could be forgotten. It does count as alive for the limits and for stages that wait for a
  clear arena.
- **If the ship is within 3.5 m** when a group is ready, it waits for up to 1.5 s, so nothing wakes up inside the player.
- Any new enemy gets the effect from its voxel data; there is nothing to draw by hand.
- **Result:**

### 4. Place the group where the ship will be
2026-12-22 · **Accepted by Claude, for the owner to judge** · Claude
- **Found while filming:** forming took 1.4 s at first. A ship at cruise speed flies 31 m in that time, so it passed
  straight through groups ahead of it while they were still harmless.
- **Fix:** forming is shorter (1.0 s for a group), and a group forms further ahead by what the ship flies in that time. It
  is just off-screen when it **wakes up**.
- **Trade-off:** ahead of a ship at full speed a group forms about 40 m away. If the ship turns round at that moment, the
  group is far off. *Lead Ship* on `SpawnPlacement` turns this down (0 = off).
- **Result:**

### 5. A formation builds up one enemy at a time
2026-12-22 · **Accepted, built, not judged in play** · Owner. The timing values: Claude.
- **How it was:** all members started within 0.3 s and each took 0.7 s, so a formation looked as if it formed all at once.
  It already moved only when the last one was complete.
- **Now:** each member takes 0.4 s and the next one starts 0.2 s later, front to back. The formation moves once the last is
  complete. An enemy that comes alone is unchanged (0.7 s).
- **At most 2 s in total** (the owner's earlier limit for formation spawn-in). Groups of more than 9 therefore start their
  members closer together: 20 Chasers start about 0.08 s apart, so several are forming at any moment.
- Settings on `Tuning/Effects/SpawnIn_Enemy`: *Formation Member Duration*, *Formation Interval*, *Formation Max Time*
  (these replace *Group Stagger*).
- **Trade-off:** a big formation is harmless for 2 s instead of 1 s. Measured by script (one run): fighting in one area,
  enemies are on both sides of the player 60% of the Peak (was 69%; 53% before this dev log), and a group wakes up 24 m away
  (was 21 m). Ahead of a ship at full speed, a big formation starts forming about 60 m away (was 40 m), because of decision 4.
- **Result:**

## Measured, before and after

(Measured with decisions 1 to 4. Decision 5 has its own numbers.)

2026-12-22, in the editor, by a script and not by a person. The old and new version got the same scripted flight and
kills, 34 s per stage. One run each, and the director's picks are random, so small differences mean nothing.

**Fighting in one area** (9 m/s, turning every 3 s):

| Stage | Left / right | Longest run on one side | Distance when it wakes up (median) | Enemies within 30 m on both sides |
|---|---|---|---|---|
| Warm-up | 3 / 11 → 6 / 8 | 7 → 2 | 35 m → 21 m | 6% → 23% of the time |
| 2nd stage | 11 / 2 → 8 / 8 | 9 → 3 | 35 m → 21 m | 0% → 17% |
| Peak | 9 / 18 → 13 / 15 | 8 → 2 | 37 m → 21 m | 53% → 69% |

The furthest a group appeared went from 107 m to 36 m.

**Flying at full speed all the time** (22 m/s, turning every 4 to 6 s): the sides are even here too (longest run 10 → 2 in
Warm-up), but enemies on both sides at once **did not improve** (Peak 13% → 11%), and neither did the distance in Warm-up
(19 m → 30 m when they wake up). The cause is number 6 above: the ship outruns whatever is behind it. Spawning can't fix
that. If it matters in play, the levers are faster formations or enemies that chase.

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **"Harmless" means switched off.** While it forms, the real enemy is inactive in the pool, so it can't be hit, move or
  attack. Only a picture of it is drawn. The other way, an "is forming" switch, would have to be checked in every enemy and
  every weapon, and forgotten once is a bug.
- **The cubes are moved by the graphics card.** Each corner of the mesh also stores the centre of its cube. The vertex
  shader starts every cube at a random place in a small ball and moves it home. The script sends one number per enemy per
  frame, the progress. The random places come from a formula fed with the cube's position (a hash), so nothing is stored.
- **It uses the same light bands as the finished enemy**, so nothing jumps when the real one takes over.
- **The screen's edge is calculated, not searched for** (`ScreenEdge`). The old way tried places until one was hidden. A
  bit of geometry (where the camera's outer line of sight meets the ring) gives the answer in one step.
- **A memory that fades** (`SideBalance`): each side keeps a sum of what it was sent, shrinking by `exp(-time / 12 s)`. Two
  numbers do the work of a list of past groups, and older groups matter less by themselves.
- **Pools here too:** effects and group records are reused, so a wave makes no garbage (thrown-away memory).
- **Measuring instead of guessing:** old and new version flew the same scripted flight. That showed what improved, and also
  what didn't: a ship at full speed still outruns everything behind it, which spawning can't fix.
- **What went wrong, and the lesson:** forming took 1.4 s, and at 22 m/s the ship had passed the group before it woke up.
  An effect that looks right standing still has to be checked at the game's real speed.

## Optimisation

- One extra mesh per enemy type (0.5 to 1.4 MB as text in the project). The movement of the cubes is done on the graphics
  card. One draw call per forming enemy. Effects are pooled (60 made at the start); nothing is created while playing.
- **Not measured in a build yet.** Worst case to check: a group of 20 forming while another one is destroyed.

## Progress

- 2026-12-22: causes found, old version measured and filmed, all four decisions built. EditMode 286/288 (the two known
  failures), PlayMode 69/69. Tested in copies of the project; not played by hand.
- Two things changed after seeing the film: the flash turned a big mine field into a white wall, so it is softer and
  tinted; and forming got shorter (decision 4).
- 2026-12-22, later: formations build up one by one (decision 5). EditMode 287/289 (the same two), PlayMode 69/69.

## Shots

| File | What it shows | Status |
|---|---|---|
| `01-before.mp4` | The old spawning: scripted flight through Warm-up and Peak | Done (Claude) |
| `02-after.mp4` | The same flight with the new spawning. The groups differ: the director's picks are random | Done (Claude) |
| `03-materialising.png` | A line of Chasers forming, the first version (before decision 5) | Done (Claude) |
| `04-both-sides.mp4` | **Owner:** play Peak, let both sides close in, boost out | To record |
| `05-wave-forming.mp4` | **Owner:** Level Debugger > Spawn a group now, ship still, a group forming in view | To record |
| `06-one-by-one.png`, `07-one-by-one.mp4` | A line of mines building up one by one, then moving (decision 5) | Done (Claude) |
