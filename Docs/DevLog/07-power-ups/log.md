# 07. Power-ups

Goal: make the player feel stronger during a run ("juice up the player"). First power-up: twin shots.

## Requirements

2026-12-22 · Owner
- Add power-ups. The first one "makes the player shoot two bullets at a time".
- It "gets only spawned once and player have to go over it".
- Ideate the look first, then build.

2026-12-23 · Owner
- "lets do another power up, health. same supply drone, but shiny green."
- "another power up, that's gives player a shield, circular shield little bigger than the ship for a certain duration."

## How it was

One cannon: one bullet at a time, 7 per second, in a straight line left or right. Nothing to collect in the arena.

## Decisions

### 1. The look of the pickup
2026-12-22 · **Decided by the owner: the supply drone** · Four looks proposed by Claude (`media/01-pickup-options.png`): light crate, supply drone, ring gate,
twin helix. All are cyan and white, because cyan means "player" in this game, and all show two bolts, so the pickup says
what it does without text.

### 2. How long it lasts
2026-12-22 · **Decided by the owner** (option recommended by Claude): the rest of the run, also after losing a ship. It comes
only once, so losing it on the first hit could not be repaired. A new run takes it away.

### 3. When and where it appears
2026-12-22 · **Owner's idea**: "after a number of kills, the drone comes into the screen from top, from outside the boundary
and just hovers at that position". Claude chose the numbers, all tunable: 40 kills by the player (crashes and the death
blast don't count), 9 m in front of the ship, 2 s to come down, hovering at height 1. It waits as long as it takes, even
when the ship flies away.

### 4. The barrels move from the drone to the ship
2026-12-22 · *Superseded by decision 7* · Proposed by Claude in the mock-up: the drone carries two gun pods; when taken, the same two pods pop onto the
ship (above and below) and the empty drone flies off. So the ship shows the power-up all the time, without a HUD icon.

### 5. Twin shots: two parallel bullets
2026-12-22 · Claude: 0.45 m above and below the ship's centre, fired at the same moment, each with full damage. Against an
enemy that needs several hits this is double damage when both hit; against small ones it mostly covers a taller strip.
The two bullets are 0.9 m apart. Fire rate is unchanged.

### 6. How it is built
2026-12-22 · Claude: the drone (`PowerUpDrop`) only knows it carries a `PowerUpEffect` asset. The next power-up is a new
asset (or a small new effect class) on a second drone; the drone's code stays the same. The cannon has a list of muzzles
instead of an "is twin" switch, so three bullets would only be a third number.

### 7. The ship keeps its own look
2026-12-23 · **Owner**: "i just need the extra shooting. no need of making modification to the ship."
- **How it was:** the pods popped onto the ship and stayed there (decision 4, clip `03`).
- **Cause:** Claude added this from the mock-up without asking about it separately; the owner had asked only for the bullets.
- **Change:** the pods, their script (`GunPods`) and its pop animation are removed, and `Ship.prefab` is exactly as it was
  before the power-up. The drone still carries the two barrels, because they show what it gives; they vanish when taken.
  The bullets start at the same places as before.
- **Consequence:** only the two bullets show that the player has the power-up.
- **Result:** (after playing)

### 8. Fix: the drone reported an error and never came
2026-12-23 · Found by the **owner** on entering Play mode ("PowerUpDrop 'Twin Shot Drone' needs a Profile (with an Effect)...").
- **Cause:** `PowerUpDrop_TwinShot` had lost its Effect and Pulse (both empty, every number at its default). That is what the
  Inspector's Reset command leaves behind; it is the likely cause, not a proven one.
- **What made it worse (Claude's mistakes):** the error listed five possible causes instead of the real one, and told the
  owner to run the menu item, which skipped a profile that already existed and so could not repair it.
- **Fix:** the references are back in the asset; the menu item now refills a profile without an Effect (numbers are kept);
  the error names the one thing that is missing and where to find it.
- **Result:** with the broken asset in a copy, the menu item repaired it and the drone came and gave twin shots. EditMode
  289/291 (the two known failures), PlayMode 72/72.

### 9. Health: a shiny green drone with one extra ship
2026-12-23 · **Owner's idea and look** (same drone, shiny green). Details by Claude:
- **How it was:** three ships per run, and no way to win one back.
- **What it gives:** the game has no health bar, one hit costs a ship, so "health" is **+1 ship** (LIVES on the HUD), with no
  upper limit. The number is on `PowerUp_Health`.
- **Look:** the same drone model with a green palette, carrying a white cross. "Shiny" is a glint that sweeps over it: a new
  option of the shared toon shader, off for everything else, because the game's look has no shiny reflections.
- **To watch:** the Spitter's and Gunner's shots are green too. The drone is much bigger and has the cross, but this has to be
  judged in play.
- **Changed while building:** the cross first sat between the drone's arms and looked like a white block. It now hangs on a
  cable below them, and so does the shield's ring.
- **Result:** (after playing)

### 10. Shield: a bubble round the ship for 8 seconds
2026-12-23 · **Owner's idea** (circular, a little bigger than the ship, for a certain time). Details by Claude:
- **How it was:** the ship could only be protected for a moment, by the shockwave or after losing a ship.
- **Size:** 1.5 m from the ship's centre; the ship is 2.2 m long.
- **What it does:** nothing can hurt the ship, beams and mine blasts included. Enemies and shots burst on the bubble's edge.
  They give no score, the same rule as for crashing into them.
- **Time:** 8 s. It blinks for the last 2 s, so no timer is needed on the HUD. The ship stays protected for 0.25 s more, so
  an enemy that is almost touching is not an unfair hit.
- **Look:** almost clear in the middle so the ship stays readable, bright in small blocks at the edge, in the player's cyan.
  Its drone is the cyan one, carrying a small ring.
- **How it is built:** the shield is its own object that follows the ship, so the ship is not changed (decision 7).
- **Result:** (after playing)

### 11. Health and shield come again
2026-12-23 · **Claude's choice, for the owner to confirm:** twin shots stay once per run (the owner's rule), but health and
shield are used up, so they come back. Health: after 80 kills, then 120 kills after it was taken. Shield: after 60, then 80.
0 in *Kills Between* means once per run. Each drone hovers at its own height (4, 1 and -2), so two never overlap.

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **A power-up is an asset** (the Strategy pattern: what happens is a part you can swap). The drone carries a
  `PowerUpEffect` and only knows "apply" and "remove". Health and shield were added as new effects; the drone needed only
  one new setting (*Kills Between*).
- **The cannon has a list of barrels**, not an "is twin" switch. One bullet is a list with one entry, two bullets a list
  with two. The effect finds it through an interface (`IMuzzles`), so it doesn't depend on that one cannon.
- **When and how high is separate from Unity.** `PowerUpDropState` is a state machine (always in exactly one phase:
  waiting, entering, hovering, leaving, gone), so its rules are tested in milliseconds without a scene.
- **Picking it up is a swept check:** the paths of ship and drone in that frame, so a boost can't jump over it.
- **The shield reuses what was there:** the ship already could be invulnerable, and enemies already burst on an invulnerable
  ship. The shield only makes the ship's contact radius bigger. No enemy, beam or shot had to learn about shields.
- **The order of scripts matters.** Ship first, then the drone (110), then the shield (120). Otherwise the bubble would
  trail one frame behind the ship.
- **The glint is a shader keyword** (a switch that builds a second version of the shader). Everything without the glint uses
  the version that doesn't contain it, so it costs the other objects nothing.
- **What went wrong, and the lesson:** the drone's error message listed five possible causes, and the menu item it
  recommended couldn't repair the real one. An error should name the one thing that is missing and where to find it, and
  a repair tool has to be tested on something broken.

## Optimisation

Not measured in a build yet. The drone does nothing until it comes, and bullets come from the existing pool, now twice as many.

## Progress

- 2026-12-22: mock-ups made.
- 2026-12-22: built, with the menu item *Cylinder Shooter > Player > Add Twin Shot Power-Up To Open Scene*. Run in copies of
  the project: EditMode 290/292 (the two known failures), PlayMode 72/72. Filmed by script in GameDirector (12 kills
  instead of 40, to keep it short). Not played by hand.
- 2026-12-23: pods removed from the ship. EditMode 289/291 (one test went with the pop animation; the two known failures),
  PlayMode 72/72, filmed again.

- 2026-12-23: health and shield built, with the menu item *Cylinder Shooter > Player > Add Health And Shield Power-Ups To Open
  Scene*. In copies of the project: EditMode 293/295 (the two known failures), PlayMode 74/74. Flown by a script in
  GameDirector (4 and 5 kills instead of 80 and 60): lives went from 3 to 4, the shield lasted 8.00 s and no ship was lost.
  Not played by hand.

## Result

Empty until the owner has played it.

## Shots

| File | What it shows | Status |
|---|---|---|
| `01-pickup-options.png` | The four looks, their size in play, and shooting before and after | Done (Claude) |
| `02-before.mp4` | **Owner:** the ship shooting single bullets at a formation, before the power-up is taken | To record |
| `03-twin-shots-scripted.mp4` | The first version, with the pods on the ship (flown by a script) | Done (Claude) |
| `05-twin-shots-no-pods-scripted.mp4` | The same without the pods (flown by a script) | Done (Claude) |
| `06-health-and-shield-scripted.mp4` | Both drones, the extra ship, the shield bursting enemies and blinking out (flown by a script) | Done (Claude) |
| `07-shield.mp4` | **Owner:** taking the shield and flying through a formation, until it blinks out | To record |
| `04-pickup.mp4` | **Owner:** the same moment played by hand, with a formation on screen afterwards | To record |
