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

### 4. A realistic fireball
2026-12-24 · **Accepted** · Owner made the rule (dev log 09, decision 8: models and city are voxel, effects and their
physics are realistic) and picked the death fireball as the next effect. Claude proposed it and chose the method.
- **How it was:** a sphere of 515 corners pushed in and out by noise, coloured in four flat steps. Filmed before the change:
  `media/07-old-fireball-scripted.mp4`.
- **What was wrong with it:** an almost flat yellow shape with straight polygon edges. It had no depth, stayed the same yellow
  until it was gone, and broke up into see-through holes instead of turning into smoke.
- **Cause:** it was only a skin. Fire has no skin: you look into it.
- **Now:** a volume of gas with a temperature. It is white-yellow at the burst, cools through orange and dark red, and what
  has cooled is smoke that rises, thins and clears within 1.5 s. The creases between the lumps glow and the lumps are dark,
  as in a real explosion.
- **Not changed:** the timing, the slow motion, the 9 m blast and when enemies die.
- **Gameplay stays readable:** the middle of the fireball empties, and once the fire has died down the smoke in front of the
  ship and enemies is thinner. The first version hid the returning ship; both were added because of that.
- **Result:** Owner, after seeing it: "The explosion now is fine", but the black edges (the smoke) don't fit the world: see
  decision 5. Scripted film: `media/08-realistic-fireball-scripted.mp4`.

### 5. The ship's energy core
2026-12-24 · **Accepted**; the blue is *superseded by decision 6*, the burning pieces stay · Owner's idea: the ship is "a very super weapon" with an energy core inside that powers it, so its
explosion should be more powerful. Two changes asked for:
- **"The black edges on the explosion is making it seem not fitting the world. This game is scifi ish."**
  - *How it was:* gas that cooled became dark smoke, which covers the city behind it (`media/08-...`). Claude's choice in
    decision 4: right for burning fuel, wrong for an energy core.
  - *Now:* cooled gas is the core's energy. It glows blue along thin threads, at the edge of the fire first and everywhere when
    the fire goes out. It only adds light, so nothing in the explosion can be darker than the city. Blue is the player's
    colour (the same as the ship and its exhaust); Claude chose it.
- **"Some fire shooting particles get thrown even farther out than the actual explosion ring. Maybe 2, 3 particles depending
  on the streak of the player?"**
  - *Now:* burning pieces of the core fly out at the burst, up to about twice as far as the 9 m blast, each with a tail of fire.
    **2 pieces at 1.00x bonus, 3 from 1.50x, 4 from 2.00x, 5 from 2.50x** (at most 5). The streak is the HUD's bonus just before
    the hit. Owner said 2 or 3; Claude let it go on to 5 for a really good streak (Most Fragments on `DeathProfile` = 3 stops it).
  - They are only a look: they hit nothing.
- Claude read "ring" as the edge of the explosion, not as a separate shockwave ring.
- **Result:** Owner, after seeing it: "the blue doesn't look good" (decision 6). Scripted film, three deaths with 1.00x, 2.00x
  and 3.00x: `media/10-energy-core-scripted.mp4`.

### 6. Bright yellow with a glowing centre
2026-12-24 · **Accepted** · Owner's idea: "The explosion yellow one can be brighter at center instead? glow? and it being bright
yellow would be what makes it better than the black edges?"
- *How it was:* orange fire that turned dark red at the end, with blue gas around it (`media/10-...`).
- *Cause:* two things made the edges look wrong. The gas around the fire had its own colour (first black, then blue), and the
  fire itself was dull: its coolest colour was a dark red, and its middle was hardly brighter than its rim.
- *Now:* the whole fire is gold to bright yellow, and white in the middle, with a light in the centre that shines through the
  fire. There is no blue and no smoke. Cooled gas is only a faint warm glow, so the edges simply fade out.
- The leftover gas is gone sooner: 1 s after the burst instead of 1.5 s. Claude's choice: a dim yellow haze looks like dirty
  smoke. The centre light goes out before the ship is back, so it doesn't hide the ship.
- **Result:** Owner, 2026-12-24: "yes keep the explosion." Scripted film: `media/11-yellow-core-scripted.mp4`.

### 7. Five seconds without a ship, then it forms out of its cubes
2026-12-24 · **Accepted**; replaces the ship's return in decision 2 · Owner's idea and numbers: "Player doesn't spawn immediately.
Let the explosion happen, the player takes good 5s to spawn again. Just like how enemy ships, the voxel particles come together
to make the ship, the player ship is formed and is invincible for 5s." Enemies "are just continuing their movement if no player is
on screen", and "stop any enemy spawning during the 5 seconds there is no player present".
- *How it was:* the ship was back 0.85 s after the hit, inside its own explosion, with 2 s of protection
  (`media/11-yellow-core-scripted.mp4`). Losing a ship hardly interrupted anything, and the explosion had no moment of its own.
- *Now:* the next ship can be flown **5 s** after the hit. In the last **1.2 s** its cubes fly together where the old ship was lost.
  Then it can't be hurt for **5 s**.
- *Enemies:* Chasers used to turn towards the ship's position even when there was no ship, so they would have circled the
  empty spot. Now they fly straight on (and level off at the arena's edge), formations stay together, Gunners hold their aim.
  Mines, Lancers and Gunners start no new attack (that was already so). Spitters keep firing: they never aim at anyone.
- *Spawning:* the director brings nothing in. It also saves no credits and its pause between groups stands still (Claude's
  choice), or the new ship would be met by everything that was held back. Case study: decision 27.
- **Claude's choices, easy to change:** the 1.2 s of forming are *part of* the 5 s; the protection counts from the moment you can
  fly; a group that was already forming when the ship was hit finishes forming (cubes that vanish halfway look like a mistake);
  the stage's clock keeps running.
- **Result:** *(open: not played by hand yet)*. In the scripted film nothing spawned in those 5 s, the 12 enemies flew on past,
  and the ship was back on time with 5 s of protection: `media/12-next-ship-forms-scripted.mp4`.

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
  no particles. It is added as light, so it needs no sorting and writes nothing into the depth image. *(Until 2026-12-24;
  replaced by the volume below.)*
- **The new fireball is ray marched** (for every pixel, a ray walks through the ball in 28 small steps and adds up what it
  meets). Each point has a density (how much gas) and a temperature. Hot gas glows, cold gas is smoke that covers what is
  behind it. The sphere mesh is still there, but only marks which pixels to work on. Still one draw call.
  - *Other options:* many flat smoke pictures (cheap to make, but we would have to buy or draw them, and big see-through
    pictures on top of each other cost a lot too), or a pre-rendered film of an explosion (always the same one).
- **The lumps are baked once into a 64 x 64 x 64 texture** (`BillowNoise` in Core, *Cylinder Shooter > Player > Bake Fireball
  Noise*). Working the pattern out at every step of every ray would be far too slow; looking it up twice is not. The pattern
  repeats without a seam, so 256 KB is enough for any size.
- **The cooling is an exponential curve** (fast first, then slower), as with anything hot. It depends on the time since the
  burst and not on the number of frames, so it looks the same at 30 and 120 FPS. `FireballGas` (Core) has all of it, tested.
- **Two clocks:** the sequence runs in real time, the gas in game time. So slow motion also slows the boiling of the fire,
  while the sequence itself keeps its length.
- **The smoke outlives the sequence:** the blast is over after 1.05 s, the last gas goes about 0.3 s later
  (0.8 s before decision 6). It harms nothing.
- **Rays stop at solid things** by reading the depth texture (an image of how far away every pixel is). So the ship can be
  *inside* the smoke. The same image tells which things are as far away as the explosion (ship, enemies), and there the smoke
  is thinned.
- **What went wrong on the way:** (1) The first render was a perfectly smooth ball. The baked texture was fine, but the
  material's field was empty: after saving a new asset, Unity's object in memory was not the one on disk. Loading it again
  fixed it. (2) Smoke was first thinned in front of *everything* solid, and the buildings showed up as rectangles in the fire.
- **What went wrong, and the lesson:** a crash when hitting a mine. The code destroyed enemies while walking through the
  list of enemies, and one mine takes its neighbours with it, so several entries vanished at once. Now it first collects
  what was touched, then destroys. Lesson: don't change a list while going through it, not even indirectly.
- **A second one:** `--` inside a UXML comment is illegal, and Unity then loads the whole file as empty. A test now checks
  that every element the scripts need is in the layout.

- **Energy instead of smoke (decision 5):** smoke *covers* (it takes light away), energy only *adds* light. Fire still covers,
  because you can't look through a real fireball. The blue is only added where no fire is in front of or behind it: blue light on
  orange gives pink, which is the enemies' colour. The first version did exactly that. *(The blue is gone since decision 6; that
  cooled gas only adds light has stayed.)*
- **The glow in the centre (decision 6)** is not a lamp in the scene. For every pixel, the shader works out how close its ray
  passes to the middle of the explosion, and adds light by that: one line of maths, no extra drawing. It is much brighter than
  a screen can show, on purpose: the bloom effect (soft light that spills around bright things) only starts above about 1.3.
- **What went wrong with decision 6:** (1) the leftover gas in dim yellow looked like mustard-coloured smoke: a dark yellow is
  brown. It is now fainter, more orange and shorter. (2) The centre light lingered as an olive patch behind the ship that had
  just come back (yellow on the purple sky). It now switches off with the heat. (3) A test looked for leftover gas 1.5 s after
  the hit, which failed when the gas got shorter. It now looks at the moment the sequence ends: test the rule ("the gas outlives
  the sequence"), not a tuned number.
- **The 5 s wait needed no new timer (decision 7).** `PlayerLifeState` always had a respawn countdown; the death sequence cut it
  short. That shortcut is gone, so one class decides when the ship is back. The countdown runs in game time: it stops when the
  game is paused, and the slow motion at the impact makes it about 0.3 s longer in real time.
- **The ship forms with the enemies' effect.** One mesh holds all the ship's loose cubes, and the shader moves them to their
  places from one number (0 = nothing, 1 = formed). So it is one draw call and nothing is worked out per cube on the CPU. Only the
  mesh (`Art/Ships/Ship_SpawnIn`) and the material (`Ship_Spawn_In`, cyan instead of magenta) are new. *Other option:* pulling the
  real debris cubes back together; nicer as an idea, but the debris is shared by everything that breaks, so nobody knows which
  cubes were the ship's.
- **No double picture and no gap:** the cubes are switched off by the same event that switches the real ship on, so it happens
  in the same frame.
- **A ship lost halfway through a turn** would have formed end-on to the camera, because turning stops when the ship is gone.
  The turn is now finished at the moment of the hit, while nobody can see it.
- **The burning pieces reuse the boost's vapour trail.** `VapourTrail` (Core) only needs a position and a strength per frame, so
  it doesn't matter whether a ship or a burning piece leaves the trail. The drawing was moved out of `VapourTrailRenderer`
  into `VapourRibbon`, so both use the same code. One small mesh per piece, made at the start, off when nothing burns.
- **They fly along the cylinder, not in a straight line** (`BlastFragment`: metres along and up). In a straight line, a piece
  20 m away would be 3 m in front of the playing field. Air stops them, gravity bends them, both worked out exactly, so the path
  is the same at any frame rate.
- **The bonus had to be remembered.** A hit resets it to 1.00x in the same moment the explosion starts, and which of the two hears
  about the hit first is luck. The sequence therefore notes the bonus every frame while the ship flies. A test covers it.
- **What we saw in the first films:** the pieces looked like tentacles (as wide at the end as at the front, and smooth). A bright
  round head and a short tail that narrows and tears made them comets. And with two pieces, both could fly straight up and down
  and leave the screen unseen: the first one now always goes to a side.

## Optimisation

Nothing is created at runtime: the fireball is a hidden child of the Player Death prefab, the game over screen is in
the scene from the start. The fireball is one draw call (additive, no shadows); its shape comes from the vertex shader.
Measured in a build: *not yet*.

2026-12-24, the new fireball: about **1.0 to 1.5 ms** per frame at 1920 x 1080 while fire or smoke is on screen (up to 1.85 s
after an impact), nothing otherwise. The old one: too little to measure. Measured by script in the editor, by drawing the same
frame with and without it, on a laptop RTX 4070; a weaker graphics card needs longer. The budget is 8.3 ms, and the game used
2.5 to 3.5. If it is ever too much: lower **Steps** on the `Death_Blast` material first.
With the blue energy (decision 5) it is the same: about 1 to 1.7 ms, one sample at 2.1. The burning pieces are at most 5 more
draw calls for about 1.5 seconds; not measured on their own.
With the yellow fire (decision 6): 0.8 to 1.6 ms, measured the same way, and for half a second less.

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

- 2026-12-24: **realistic fireball** (decision 4). New: `FireballGas` + `IFireballSettings`, `BillowNoise` (Core),
  `FireballSetup` (Editor), `Art/VFX/Fireball_Noise`; `DeathBlast.shader` rewritten; `DeathProfile` got Cool Seconds, Smoke
  Seconds, Rise Speed and Hollow. No scene or prefab changed. EditMode 326/328 (the two known failures, 7 new tests),
  PlayMode 78/78. Not played by hand.

- 2026-12-24: **energy core** (decision 5). New: `BlastFragment` + `IFragmentSettings` (Core), `BlastFragments`,
  `VapourRibbon` (Runtime), `Materials/VFX/Blast_Fragment`, `Tuning/Player/Vapour_BlastFragment`. `PlayerDeath` prefab: only
  additions (Blast Fragments + 5 "Burning Piece" children), made by *Cylinder Shooter > Player > Add Burning Pieces To Death
  Prefab* (already run). `DeathProfile`: "Smoke Seconds" is now called "Afterglow Seconds" (its value is kept). EditMode 336/338
  (the two known failures, 10 new tests), PlayMode 79/79 (1 new). Not played by hand.

- 2026-12-24: **bright yellow explosion** (decision 6). `DeathBlast.shader`: new colours, a light in the centre, no blue.
  `DeathProfile`: Afterglow Seconds 1.5 -> 1. No scene or prefab changed. EditMode 336/338 (the two known failures), PlayMode
  79/79 (one test changed, see the technical part). Not played by hand.

- 2026-12-24: **the next ship** (decision 7). New: `ShipReforming` (Runtime), `ShipReformingSetup` (Editor),
  `ChaserSteering.KeepCourse`, `IPlayerWatch.IsPresent`, `DirectorState.PlayerGone`, `Art/Ships/Ship_SpawnIn`,
  `Materials/VFX/Ship_Spawn_In`. `PlayerDeath` prefab: only additions (made by *Cylinder Shooter > Player > Set Up Ship
  Re-Forming*, already run; run it again after changing the ship's model). `PlayerLifeTuning`: Respawn Delay 10 -> 5,
  Invulnerability Duration 2 -> 5. `DeathProfile`: Form Seconds is new, Respawn At is gone (nothing uses it any more).
  EditMode 342/344 (the two known failures), PlayMode 81/81. Not played by hand.

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | **Before:** the old death (ship shatters, 10 s wait, comes back) | `media/01-before-old-death.mp4` | |
| 2 | Renders of the fireball and the game over screen (made by Claude) | `media/02-*` | Done |
| 3 | A death in GameDirector: slow motion, swell, burst, nearby enemies breaking apart, ship back (recording, and a slowed copy) | `media/03-death.mp4` | |
| 4 | LIVES counting down x3, x2, x1, x0 on the HUD | `media/04-lives.png` | |
| 5 | Dying on LIVES x0: game over with NEW BEST, then Replay; a second run showing the saved best | `media/05-game-over.mp4` | |
| 6 | The Player Death object and DeathProfile in the Inspector | `media/06-setup.png` | |
| 7 | The old fireball (scripted, made by Claude) | `media/07-old-fireball-scripted.mp4` | Done |
| 8 | The realistic fireball (scripted, made by Claude) | `media/08-realistic-fireball-scripted.mp4` | Done |
| 10 | The energy core explosion with 2, 4 and 5 pieces (scripted, made by Claude) | `media/10-energy-core-scripted.mp4` | Done |
| 11 | The bright yellow explosion (scripted, made by Claude) | `media/11-yellow-core-scripted.mp4` | Done |
| 12 | The 5 s without a ship, enemies flying on, the ship forming (scripted, made by Claude) | `media/12-next-ship-forms-scripted.mp4` | Done |
| 13 | The same in play: get hit while Chasers follow you, wait, then fly through an enemy in the first 5 s | `media/13-next-ship-in-play.mp4` | |
| 9 | The explosion in play: die next to a formation at 1.00x, then with a bonus of 1.50x or more, then on the last life | `media/09-realistic-fireball-in-play.mp4` | |
