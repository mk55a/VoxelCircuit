# 02. Scoring and the in-game HUD

Goal: a score and a bonus multiplier that reward playing well, shown in a UI Toolkit HUD.

## Requirements

2026-12-01 · Owner
- **Score, top right**, shown as five digits (`00000`). 99999 is the most any level should reach: levels are tuned so
  it is never crossed, but if it ever is, the display simply grows (`100000`).
- **Rolling count:** points are not added in one jump. Adding 50 counts up 0, 10, 20, 30, 40, 50. The count speeds up
  as it goes: for +200 the first 50 roll at the starting speed, then faster and faster.
- **Bonus multiplier, top centre** (the owner called it "bonus xp"): starts at **1.00x** and rises in small steps
  (1.01x, 1.02x, 1.03x...), sometimes **spiking** (e.g. to 1.13x).
- **Colours:** green while it is building; **yellow** when the player is close to losing it; **red and blinking** just
  before it is lost; then it falls back to **1.00x in white**.
- Open (owner): is score given **per kill** (a value set per enemy) or **per hit**?
- Earlier (2026-11-30, dev log 01): lives shown as "x3". Not mentioned in this request.

## Decisions

### 1. Score per kill or per hit
2026-12-01 · **Accepted** · Asked by the owner; Claude recommended per kill. Owner: "it should be per kill, or per
destroy. only no need of per hit." Each enemy type has its own kill score.

### 2. Points added = kill score x bonus, rounded to the nearest 10
2026-12-01 · **Accepted** · Owner (the last digit is always 0; 50 x 1.1 = 55 becomes 60).

### 3. The roll is faster the further behind it is
2026-12-01 · **Accepted** · Owner picked option B of the mock-up: a big gap rolls fast from the start and slows as it
catches up. With big gaps the digits visibly move in 100s and 1000s; the last digit stays 0.

### 4. The bonus
2026-12-01 · **Accepted** · Owner.
- Every kill adds +0.01x, shockwave kills too (a shockwave killing 50 adds +0.50x at once). **No cap** for now.
- A **keep time** refills on every kill; it is **not shown**. Its phases are configurable, e.g. keep time 10 s:
  green until 5 s have passed, yellow until 7 s, red and blinking until 10 s, then back to **1.00x in white**.
- Getting hit or dying drops it to 1.00x at once.
- Every increase makes the text **bounce** (grow and shrink). Owner: "with 20 increments it becomes like that 10
  times" (Claude's reading: one bounce per 2 steps, so +0.20x bounces 10 times; to be confirmed).
- No progress bar under it (owner).

### 5. Score display
2026-12-01 · **Accepted** · Owner: top right, starts at 0, five digits (`00000`), no need to keep under 99999 (the
display grows past it). Lives: later.

### 6. Build details decided while building
2026-12-01 · **Made by Claude** while building (owner: "okay build it then").
- **Only the player's kills score.** Every enemy death now carries a cause (`Shot`, `Contact`, `Self`). Crashing into
  the ship and a mine going off by itself next to the player do not score. Mines set off by a shot, and their chain
  reactions, do.
- **Kills in one frame count as one rise.** The score service collects the frame's kills and raises the bonus once at
  the end of the frame, so a shockwave is one spike (+0.20x for 20 kills) with one train of bounces. Each of those kills
  is scored at the bonus it found.
- **The bonus is kept exact.** 0.01 has no exact binary form, so the bonus is rounded to 4 decimals; otherwise
  50 x 1.10 could be 54.99999 and round down to 50.
- **The score's digits are 7 separate labels** set from ten cached strings ("0" to "9"), so the rolling number builds
  no new text while it counts (project rule: no per-frame garbage). Fixed-width digits stop the number jiggling.
- **Bounce reading:** one bounce per 2 bonus steps, at least one per rise (+0.20x bounces 10 times). It is a setting.
- **Kill scores:** Chaser 50, Bomber 100 (a field on each enemy definition).
- The HUD is a **prefab** (`Prefabs/UI/Hud`) so every level scene can use it; the score service sits next to
  GameInstaller, which registers it. *Cylinder Shooter > UI > Add HUD To Open Scene* adds both without changing anything
  else in the scene.
- **Result:**

### 7. Lives on the HUD
2026-12-01 · **Accepted** · Owner: top left, "Livesx3, Livesx2, Livesx1, Livesx0". Shown as `LIVES x3` in the HUD's
caption style (Claude). The death sequence and game over that go with it are dev log 03.

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **Events, not polling between systems** (the Observer pattern: one part announces, others listen). The enemy pool
  reports a kill, the score service scores it, and the HUD hears that the bonus rose. An enemy knows nothing about
  score. The HUD knows the score only through an interface (`IScoreReadout`), so it can be tested with a fake one.
- **Kills are collected during the frame and counted at its end** (`LateUpdate`, which Unity runs after every `Update`).
  A shockwave that kills 20 is then one rise and one train of bounces, whatever order the enemies died in.
- **Whole numbers where it must be exact.** The bonus is stored as a number of steps, not as 1.01, 1.02... Computers can't
  store 0.01 exactly, so adding it a hundred times drifts. The value is worked out from the steps and rounded.
- **No garbage while it counts.** Garbage is memory that is used once and thrown away; collecting it causes hitches.
  A rolling score would build a new text every frame, so the number is separate labels that reuse ten ready-made texts,
  "0" to "9". The bonus does build a new text, but only when it changes.
- **Colours are USS classes** (styles by name, like on a web page). The script only says "warning" or "critical"; which
  yellow or red that is stays in the style file.
- **The HUD uses real time**, so it keeps rolling and bouncing at normal speed during slow motion.
- **What went wrong, and the lesson:** the score never updated in the real scene, because `GameInstaller` runs first and
  called the service before its own `Awake`. The tests had used the opposite order. The service now prepares itself on
  whichever call comes first, and a test uses the scene's real order.

## Optimisation

The HUD must cost nothing noticeable: text changes only when a value changes (no string building every frame), one
UI Toolkit panel drawn on the screen. Measured in a build: *not yet*.

## Progress

- 2026-12-01: requirements logged; interactive mock-up of the score roll and the multiplier colours shown in the chat.
- 2026-12-01: second mock-up with the owner's answers (no bar, timed colour phases, bounce, rounding to 10).
- 2026-12-01: **built.**
  - Core (`Core/Scoring`): `ScoreKeeper` (points = kill score x bonus, rounded), `BonusMultiplier` (steps, keep timer,
    colour phase), `RollingCounter` (the shown number, faster the further behind), `BounceTrain` (queued bounces),
    `IScoreSettings`, `IScoreReadout`, `IKillReport`. `DestructionEvent` gained a `Cause`.
  - Runtime: `ScoreProfile` and `ScoreService` (`Runtime/Scoring`), `HudProfile` and `HudView` (`Runtime/UI/Hud`),
    a Kill Score on `EnemyDefinition`, kill reports from `EnemyPool`, an optional Score field on `GameInstaller`.
  - UI Toolkit: `UI/Hud/Hud.uxml` + `Hud.uss` on `UI/Screen_Panel`; prefab `Prefabs/UI/Hud`.
  - Tuning: `Tuning/Scoring/ScoreProfile` (bonus per kill 0.01, round to 10, green 5 s, yellow 7 s, lost at 10 s),
    `Tuning/UI/HudProfile` (roll step 10, min speed 100/s, catch-up 4, 5 digits, 2 steps per bounce, 0.16 s, +35%,
    4 blinks/s).
  - Added to `GameDirector` by the menu item (the scene only gained objects: "Score" and "HUD").
  - Problem hit: a test counted 21 steps instead of 20, because NUnit reuses one test object and the counter carried
    over from the previous test. The test now resets it.
  - Tests: EditMode 242/244 (the two known failures; 20 new scoring tests), PlayMode 44/44 (5 new).
  - Renders of the real HUD prefab (headless, throwaway test, deleted after): `media/03a`-`03e`.
    **Not yet played by hand.**
- 2026-12-01: **bug found by the owner in play: the score did not update.** Cause: `GameInstaller` (execution order
  -100) calls `ScoreService.Initialize` in its own Awake, before the score service's Awake had created its score
  keeper, so Initialize returned without subscribing to kills. The tests had missed it because they woke the service
  first and initialized it after, the opposite of the real scene. Fix: Initialize sets the service up itself
  (`EnsureReady`), whichever runs first. New test `InitializedBeforeItsAwake_StillScores` uses the scene's order.
  Lesson: test services in the order the composition root really calls them. **Owner confirmed in play: the score
  updates.** The automated tests were not re-run after the fix (Unity was open).

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | **Before:** GameDirector in play, no HUD | `media/01-before-no-hud.png` | |
| 2 | The mock-ups in the chat, mid-roll with the multiplier yellow | `media/02-mockup.png` | |
| 3a-e | Renders of the HUD: start, rolling + bounce, yellow, red, six digits (made by Claude) | `media/03a`-`03e` | Done |
| 4 | GameDirector in play: a group dies, the score rolls, the bonus bounces (recording) | `media/04-hud-in-play.mp4` | |
| 5 | A shockwave multi-kill: the bonus spikes and bounces many times (recording) | `media/05-shockwave-spike.mp4` | |
| 6 | Waiting until the bonus goes yellow, red and blinking, then white 1.00x (recording) | `media/06-bonus-lost.mp4` | |
| 7 | Hierarchy of GameDirector with "Score" and "HUD"; GameInstaller's Score field | `media/07-scene-setup.png` | |
| 8 | Profiler in a build during a big roll (frame time, GC Alloc) | `media/08-hud-profiler.png` | |
