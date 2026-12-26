# 08. Debris lands on the base ring only

Goal: when an enemy or the ship breaks into cubes, the cubes land on the ring you can see, or fall past it.

## Requirements

2026-12-23 · Owner (with a marked screenshot: 1 = behind the ring, 2 = in front of it)
- Area 1: pieces should not fall on the city side of the ring.
- Area 2: pieces "are still staying on top"; only the centre is solid ground. "Falling out of in area 2 they basically
  should fall down to whatever height."
- "Only particles that actually fall on base ring will still be as they are. They can obviously bounce off it and fall
  into 2."
- "The force applied on voxel particles when enemies or players explode should only be directed across the base ring or
  into 2, instead of some going towards the city itself."

## How it was, and the cause

- The floor was an **endless flat plane** at the height of the deck, made before the ring existed. Unity's particle
  collision only offers flat planes or physics colliders, so everything stopped at that height, ring or not.
- The blast threw cubes evenly in **all** directions, including into the city. A small push toward the camera
  (0.5 to 2.5 m/s) was too weak against a blast of 2 to 6 m/s.

## Decisions

### 1. An inward throw is turned round
2026-12-23 · **Accepted, built, not judged in play** · Rule: Owner. How: Claude.
- Of each cube's speed, only the part that points into the city is changed: it now points toward the camera. The speed
  along the ring and upward stays as it was tuned.
- All speed toward the camera is multiplied by **Off The Ring** (new, on each Debris profile, 0.35). Without it nearly
  everything would fly off the front and the ring would stay empty.
- It works for enemies and the player's ship alike, because both use the same debris effect.
- **Result:** (measured) below. (Played)

### 2. Only the ring is solid
2026-12-23 · **Accepted, built, not judged in play** · Rule: Owner. How: Claude.
- Each cube asks: is there ring under me, and did I cross its top in this frame? If so it bounces, slides and rests.
  Otherwise it keeps falling until its lifetime ends.
- It uses the same layout code that builds the ring's mesh, so cubes also fall through the **missing plates** (Claude's
  addition; it follows from "only particles that actually fall on base ring").
- **Not chosen:** physics colliders on the ring (a physics query per cube), and more planes (the ring is curved).
- Scenes without a ring keep the flat floor.

## How it works (technical)

- **The landing check runs as a job** (work on another CPU thread). The main thread, which runs the game's scripts, only
  starts it, so checking up to 4000 cubes doesn't hold up the frame. Unity offers this for particles
  (`IJobParticleSystem`): the job reads and changes the cubes' positions and speeds directly, without copying them out
  and back. Code: `DebrisLandingJob`.
- **Burst** (Unity's compiler that turns such jobs into fast machine code) is switched on for it. The gain is not
  measured yet.
- **Swept check** (tests the whole movement of a frame, not only where the cube ended up): a fast cube can't skip through
  the ring between two frames. The bullets use the same idea.
- **One source for the ring's shape:** the mesh and the landing check both ask `ArenaRingLayout` which plates exist, so
  the holes you see and the holes cubes fall through can't drift apart. A test compares them.
- **The maths is separate from Unity** (`RingDeck` and `DebrisLanding` in Core), so bouncing, sliding and falling are
  tested without starting the game.
- **Idle cost:** a timer, set at each explosion to the longest cube lifetime, stops the job from being started when
  nothing is left to land.
- **What went wrong: two threads, one set of data.** Leaving the scene freed the ring's data while the job was still
  reading it; now the code waits for the job first (`JobHandle.Complete`). And asking the particle system for its piece
  count while Unity was scheduling its update broke its bounding box now and then; the timer replaced that question.
  Lesson: while a job may be running, don't free, read or change what it shares.

## Optimisation

The check runs on a worker thread (a job, compiled with Burst), not in the frame's main work, and makes no garbage. Worst
case, 4000 cubes at once, in the editor **without** Burst and on one thread: 0.8 to 1.0 ms. In a build: *not measured yet*.

## Progress

- 2026-12-23: old version filmed and measured first, then built. The same 12 Chaser bursts in GameDirector, before and
  after, counted ten times per second (a cube is counted again each time):

| Cubes at the height of the deck | Before | After |
|---|---|---|
| on the ring | 22% | 92% |
| in front of it | 72%, lying on nothing | 8%, falling past |
| on the city side | 6% | 0 |

  In the air, 747 counts were over the city before and 0 after.
- Bug found by the test film: leaving the scene freed the ring data while the job could still be reading it. Fixed, with
  a test.
- Second bug, found by the new tests: Unity logged "invalid MinMaxAABB" (a broken bounding box) now and then, only with
  the ring connected. The landing code asked the particle system for its piece count while Unity was still scheduling that
  system's update. A plain timer now decides whether anything is left to land. After that: 0 messages in 81,000 frames.
- Tested in copies: EditMode 303/305 (the two known failures), PlayMode 76/76. Not played by hand.

## Shots

| Shot | Shows | File | Done |
|---|---|---|---|
| The problem | The owner's marked screenshot | `media/01-problem.png` | yes |
| Before and after | The same 12 bursts: old on top, new below (test copy) | `media/02-before-and-after-scripted.mp4` | yes |
| In play | Fly low, shoot a formation: cubes gather on the ring, others drop in front and through a missing plate | `media/03-in-play.mp4` | no |
