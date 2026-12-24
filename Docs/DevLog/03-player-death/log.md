# 03. Player death, explosion and game over

Goal: dying should feel heavy and clear the area, the ship should come straight back, and the last death should end
the run with a game over screen.

## Requirements

2026-12-01 · Owner
- On contact with an enemy: **slow the game down** and **immediately** start an explosion. Every enemy within a
  configurable radius dies. As the explosion fades, the ship **reappears at the same place**.
- **Timing:** "it slows down at the moment of impact, explosion starts, speed goes back to normal at the release of
  explosion outwards so explosion feels heavier."
- **Look:** "a yellow explosion, like a normal explosion of a ship. just an irregular sphere like shape that goes
  outwards and fades away." Enemies caught in it: **debris only**, not their usual hit explosion.
- Enemies destroyed by the death explosion give **no score** (owner picked the recommended option).
- **Last life:** a **game over screen** with the run's score, and if it is the best, "your new best score", plus
  **Replay** and **back to menu**.
- Lives on the HUD (logged in dev log 02, decision 7).

## Decisions

### 1. Build the mechanics now, with the owner's look
2026-12-01 · **Accepted** · Owner chose the look (yellow irregular fireball, debris only for enemies) instead of the
planned "fire-like explosion with a shockwave ring" (backlog 7) or reusing the pulse effect (Claude's suggestion).

### 2. The sequence
2026-12-01 · **Made by Claude** from the owner's description.
- A timeline in real seconds (so slow motion does not stretch it): **impact** (game at 15% speed, the fireball swells
  for 0.35 s), **burst** (speed snaps back within about 0.25 s, the fireball grows out to the blast radius and burns
  away over 0.7 s), the **ship reappears** 70% into the burst with its usual 2 s of invulnerability. All in a
  `DeathProfile`.
- Enemies die as the **growing fireball reaches them** (not all at once), so it reads as a front; anything reaching
  the fireball during the burst dies too.
- The slow motion returns to the speed it started from, not always to 1, because the Level Debugger can change speed.
- A new destruction cause `Blast`: no pulse, no score, and mines just pop (no chain reaction).
- **Last life:** *(superseded by decision 3)* the ship's life gets a `Dead` state (no respawn) when it is destroyed on LIVES x0; a tuning switch
  (`End Run When Out Of Lives`, on) keeps the old always-respawn behaviour for test scenes.
- **Game over:** shown when the sequence ends on the last life; the game is frozen behind it. Replay reloads the
  scene, Menu loads MainMenuScene; Left/Right + Enter like the main menu. Best score per level is kept on the player's
  machine (PlayerPrefs). Flat on the screen in the menu's glass style for now; it could move onto the arena glass later.
- **Result:**

### 3. Lives count the ships left, including the one flying
2026-12-01 · **Accepted** · Owner, after playing: "when livesx0 it still is playing. livesx1 is the last life right?
3 shows we have 3 lives." Claude had built lives as *spare* ships (x3 = four ships, game over on dying at x0).
Now **LIVES x3 = three ships**, **LIVES x1 = the last ship**, and losing it ends the run (the HUD shows x0 behind the
game over screen). The tuning switch `End Run When Out Of Lives` still turns game over off for test scenes.
- **Result:**

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **A timeline in real seconds.** The game slows down through Unity's time scale (one number that speeds up or slows down
  the whole game). The death sequence itself runs on unscaled time (real time); otherwise its own slow motion would slow
  it down too. `DeathSequenceState` only decides *when* things happen; `PlayerDeathSequence` moves time, fireball and ship.
- **It gives time back as it found it.** The speed is remembered at the impact and restored at the end, and also if the
  scene closes halfway. Always setting it to 1 would break the Level Debugger's speed control.
- **The explosion is a growing distance check**, not physics: each frame of the burst, every enemy closer than the
  fireball's edge dies. That is why enemies die as it reaches them. Distances are compared squared, which avoids a square
  root per enemy.
- **Every death says why** (`DestructionCause`: shot, contact, blast, by itself). Score, effects and mines each decide
  from that. Without it, every system would need its own special case for the player's explosion.
- **The fireball is a sphere pushed into lumps by the vertex shader** (it places every corner of the mesh): one draw call,
  no particles. It is added as light, so it needs no sorting and writes nothing into the depth image.
- **What went wrong, and the lesson:** a crash when hitting a mine. The code destroyed enemies while walking through the
  list of enemies, and one mine takes its neighbours with it, so several entries vanished at once. Now it first collects
  what was touched, then destroys. Lesson: don't change a list while going through it, not even indirectly.
- **A second one:** `--` inside a UXML comment is illegal, and Unity then loads the whole file as empty. A test now checks
  that every element the scripts need is in the layout.

## Optimisation

Nothing is created at runtime: the fireball is a hidden child of the Player Death prefab, the game over screen is in
the scene from the start. The fireball is one draw call (additive, no shadows); its shape comes from the vertex shader.
Measured in a build: *not yet*.

## Progress

- 2026-12-01: **built.**
  - Core: `DeathSequenceState` + `IDeathSettings` (timeline, time scale, respawn moment), `PlayerLifeState` (`Dead`,
    `CompleteRespawn`, `ILivesReadout`), `DestructionCause.Blast` + `IBlastTarget`, `BestScoreBook` + `IBestScoreStore`.
  - Runtime: `PlayerDeathSequence` + `DeathProfile` (`Player/Death`), `GameOverScreen` (`UI/GameOver`),
    `PlayerPrefsBestScoreStore`; Chaser, Drifter and Bomber can be blasted; `PulseOnDestroyed` skips blast kills;
    `PlayerLife` gives the HUD its lives.
  - Shader `VoxelCircuit/Death Blast` (a Unity sphere pushed into lumps by animated noise, white-yellow core, orange
    rim, flat colour bands, burns away as it fades). Material `Materials/VFX/Death_Blast`.
  - Prefabs `Prefabs/Player/PlayerDeath`, `Prefabs/UI/GameOver`; UXML/USS `UI/GameOver`. Added to GameDirector by
    *Cylinder Shooter > UI > Add HUD To Open Scene* (the scene only gained objects).
  - Problems hit: (1) the first fireball render was pure white: its colours were far too bright (HDR values of 4);
    toned down to about 1.5. (2) The game over layout loaded **empty**: an XML comment in it contained two hyphens in a
    row (writing out a class name with `--`), which is illegal in XML, so Unity dropped the whole file. A new test now
    checks that the HUD and game over layouts have every element their scripts use.
  - Tests: EditMode 251/253 (the two known failures; 9 new), PlayMode 47/47 (2 new: the sequence clears a near
    enemy and not a far one, restores speed and brings the ship back; the last life ends the run).
  - Renders: `media/02-*` (fireball at impact, charged, burst, fading; game over). **Not yet played by hand.**
- 2026-12-01: **bug found by the owner in play:** `ArgumentOutOfRangeException` in `PlayerContact.LateUpdate` when
  the ship hit an enemy. Cause (older than this feature): contact looped over the hazard list and destroyed each hazard
  it touched inside the loop; a mine's blast also destroys its formation mates, which removes several entries from the
  same list, so the loop's index pointed past the end. Fix: collect the touched hazards first, then destroy them (the
  pattern the Bomber already uses for its own blast), skipping any an earlier blast already destroyed; one reusable
  list, no per-frame allocation. New test `Contact_WhereOneHazardDestroysOthers_DoesNotBreak`. Not yet compiled or run
  (Unity was open).

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | **Before:** the old death (ship shatters, 10 s wait, comes back) | `media/01-before-old-death.mp4` | |
| 2 | Renders of the fireball and the game over screen (made by Claude) | `media/02-*` | Done |
| 3 | A death in GameDirector: slow motion, swell, burst, nearby enemies breaking apart, ship back (recording, and a slowed copy) | `media/03-death.mp4` | |
| 4 | LIVES counting down x3, x2, x1, x0 on the HUD | `media/04-lives.png` | |
| 5 | Dying on LIVES x0: game over with NEW BEST, then Replay; a second run showing the saved best | `media/05-game-over.mp4` | |
| 6 | The Player Death object and DeathProfile in the Inspector | `media/06-setup.png` | |
