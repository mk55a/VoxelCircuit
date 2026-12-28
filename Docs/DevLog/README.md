# Dev log

How VoxelCircuit was actually built: one folder per feature, written as the work happens, so the write-ups can be made
from real notes instead of memory.

## How it works

- Every feature gets a folder `NN-feature-name/` with a `log.md` and a `media/` folder.
- `log.md` has six parts:
  1. **Requirements**: what was asked for, and by whom (owner or Claude), in the words used at the time.
  2. **Decisions**: numbered, dated, with who proposed and who decided, the options that were weighed and why one won.
     Old decisions are never rewritten; they are marked *Superseded by N*.
  3. **How it works (technical)**: the engineering choices, in simple language: what was used, why, what else was
     possible, and what went wrong and taught us something. (Added to logs 01-07 afterwards.)
  4. **Optimisation**: what it costs (ms per frame, memory, draw calls), measured in a build, before and after.
  5. **Progress**: dated notes of what got built, what broke and how it was fixed.
  6. **Shots**: the screenshots and recordings to take, what each must show, its file name, and whether it is done.
- *Result* lines stay empty until there is real evidence (a playtest, a measurement, a build).
- Media goes in the feature's `media/` folder, named `NN-short-description.png` / `.gif` / `.mp4`.

## Features

| # | Feature | Status | Log |
|---|---|---|---|
| — | Game director (spawning, waves, credits, difficulty modes) | Built (v5), not playtested | [Case study](../CaseStudies/GameDirector/decision-log.md) (older format, kept as it is) |
| 01 | Front-end UI: curved menu and in-game HUD | New main menu (tunnel dial) built, not played by hand yet; the HUD is in 02 and 17 | [log](01-front-end-ui/log.md) |
| 02 | Scoring and the in-game HUD | Built, works in play (owner, 2026-12-01) | [log](02-scoring-hud/log.md) |
| 03 | Player death, explosion and game over | Built, not played by hand | [log](03-player-death/log.md) |
| 04 | First itch.io release (build and upload) | Preparing | [log](04-itch-release/log.md) |
| 05 | Arena border and ring enemies | Border, Lancer, Spitter and Gunner built; not judged in play yet; colours open | [log](05-arena-border-ring-enemies/log.md) |
| 06 | Enemy spawning: closer, both sides, materialising | Built and measured by script; not judged in play yet | [log](06-enemy-spawning/log.md) |
| 07 | Power-ups: twin shots, health, shield | Built, not played yet | [log](07-power-ups/log.md) |
| 08 | Debris lands on the base ring only | Built and measured by script; not judged in play yet | [log](08-debris-on-the-ring/log.md) |
| 09 | Boost: a gauge round the ship, ramming, a shock cone | Built, not played by hand yet | [log](09-boost/log.md) |
| 10 | Plasma bullets that turn to vapour | Built, not played by hand yet | [log](10-plasma-bullets/log.md) |
| 11 | Kill explosions: fire when shot, plasma when rammed | Built, not played by hand yet | [log](11-plasma-kills/log.md) |
| 12 | New player ships: a triangular fighter and a slow green one | Built, not played by hand yet | [log](12-new-ships/log.md) |
| 13 | New enemy looks | Built, not played by hand yet | [log](13-new-enemies/log.md) |
| 14 | Chasers keep apart: no more stacks | Built and measured by script; not judged in play yet | [log](14-chasers-keep-apart/log.md) |
| 15 | Homing Chasers: a drone without a top side | Built: Falcon with a pilot and a lunge; not judged in play yet | [log](15-homing-chasers/log.md) |
| 16 | The shockwave, made realistic | Plasma front built; it opens into the same ( ) everywhere; last change not played by hand | [log](16-shockwave/log.md) |
| 17 | The top of the screen and the game over screen | Built: Heat HUD, shockwave stock, game over along the ring; not played by hand yet | [log](17-hud-and-game-over/log.md) |

Features built before this log started (ship, shooting, shockwave, city, look) are in the git history and the README
progress GIFs. They can be written up later from those.
