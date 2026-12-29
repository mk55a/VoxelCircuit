# Game Director: decision log

How the requirements and decisions changed, and why. New entries go at the bottom. Old entries are never rewritten: when a
decision changes, the old one is marked *Superseded* and a new one explains what was learned.

**Status:** *Requirement* (the owner asked for it) · *Accepted* (the owner chose it) · *Proposed* (suggested, not yet agreed) ·
*Built* · *Superseded*

**Who:** the owner sets requirements and decides. Claude (AI assistant) proposed options and drafted the design documents.
Each entry says which is which, so the case study credits the right one.

Entries 1 to 12 were written on 2026-11-25 from the conversation, not at the time.

---

### 1. Build the director before the pool and the spawn-in
2026-11-23 · **Accepted** · Owner
- **Problem:** the backlog put formation spawn-in and the enemy pool first.
- **Decision:** director first, in its own `GameDirector` scene, after a project clean-up.

### 2. Intensity must be tuned in the editor, by playing
2026-11-23 · **Requirement** · Owner
- **Asked for:** "i need to be able to play test it, and change it."
- **Consequence:** all values live in assets, not code.

### 3. Budget earned per second
2026-11-23 · **Superseded by 5** · Proposed by Claude
- **Idea:** the director earns budget over time, faster at high intensity, and buys groups with it. The owner liked buying groups with a cost.
- **Why it changed:** it measures what was bought in the past, not what the player faces now.

### 4. Enemy types have a cost; runs must not be predictable; stages must send events
2026-11-23 · **Requirement** · Owner
- Cheap enemies should come in larger numbers as intensity rises.
- A finished level must be reusable ("level 1, easy") but still feel different each time.
- UI and power-ups need events at the stages of a level.
- A player who is doing well could be challenged more. A multiplier is planned; score doesn't exist yet.

### 5. Follow the threat that is on screen
2026-11-23 · **Superseded by 7** · Proposed by Claude (design version 1)
- **Idea:** target = intensity × peak threat. Spawn when the total cost of living enemies is below it.
- **Also proposed:** a random seed per run, and difficulty as multipliers on a level.
- **Note:** version 1 of the document was overwritten by version 2 before this log existed, so only this summary remains.

### 6. Enemy count is not difficulty
2026-11-23 · **Requirement** · Owner. **The turning point of the design.**
- **Observation:** near spawns are more urgent; enemies crowding and charging at the player matter; a wave formation forces
  moving and shooting while a horizontal line can be shot standing still. "formations x enemy types x spawn locations x number of enemies".
- **Consequence:** decision 5 was not enough. Two groups of equal cost can feel completely different.

### 7. Two measurements: predicted threat and live pressure
2026-11-23 · **Proposed** · Claude (design version 2), answering 6
- **Idea:** predict a group's threat before buying it; separately measure the danger around the player now (distance, charging, crowding, mix).
- **Trade-off:** many more numbers to tune. Hence the recorder, to set them from playtests.
- **Not proven:** every factor value is a guess so far.

### 8. The director is a tool
2026-11-23 · **Requirement** · Owner
- **Reason:** "since my skill set is to be a tools engineer". The editor tool is part of the result, not a helper.

### 9. Bomber: a fuse, and a chain reaction only when shot while armed
2026-11-23 · **Built** · Behaviour decided by owner, code drafted by Claude
- **Decision:** shot before arming, it pops. Shot while armed, it destroys members of its own formation.
- **Effect on the director:** `IFormationMember` was added, so a spawner no longer needs to know enemy types.

### 10. Level → Waves → Stages, with enemies allowed per stage
2026-11-25 · **Requirement** · Owner
- **Asked for:** design down to the stage; enemies must not appear in stages or waves they don't belong to; new wave types
  later, such as a boss.
- **Effect:** the stage replaces the repeating build-up / peak / relax cycle of version 2 (design version 3, *Proposed* by Claude).
  "Wave card" was renamed "squad", because "wave" now means part of a level.

### 11. A separate debug window, with Skip different from Finish
2026-11-25 · **Requirement** (debug window, skip, finish) · Owner. **Proposed** (the details) · Claude
- **Problem:** testing minute 8 should not take 8 minutes.
- **Idea:** Skip moves on with no rewards; Finish runs the real ending. End events carry the reason.

### 12. Music follows the intensity
2026-11-25 · **Requirement** · Owner. **Proposed** (how) · Claude
- **Asked for:** intense music at intense moments, another track for rest or warm-up, with transitions. Plan now, build later.
- **Risk identified:** pressure changes constantly, so music could flicker. Proposed: two thresholds, a minimum hold, and switching on the bar.

### 13. Enemies should not overlap too much
2026-11-25 · **Requirement** · Owner
- **Found when checked:** every formation uses 1.8 m spacing. The Chaser model is 1.8 m long with a 2.0 m hit circle, and the
  Bomber is 1.9 m tall, so grids and vertical lines already touch or overlap slightly.
- **Proposed (Claude):** spacing warnings, reserved cells, and separation for Chasers that have broken off.

### 14. Use regions of the arena to choose where to spawn
2026-11-25 · **Requirement** · Owner. **Proposed** (the grid) · Claude
- **Asked for:** split the arena into four invisible regions, choose which to populate, leave the player room when wanted, and
  challenge the lanes the player keeps using so they have to move.
- **Finding:** a quarter is 94 m, the screen shows about 36 m. Four is too coarse.
- **Proposed instead:** about 12 sectors x 3 height lanes, tunable, with an open route rule.
- **Risk:** punishing a lane can feel unfair if the player can't see why.
- **Not tested:** whether players really stay in two lanes. Record positions first.

### 15. Build now, or keep designing?
2026-11-25 · **Proposed** · Claude. Waiting for the owner
- **Proposal:** build the runners and debug window now. They don't depend on 13 or 14. Add the grid after a first playable level.

### 16. Build the runners and debug window, then playtest and iterate
2026-11-25 · **Accepted** · Owner (answers 15)
- **Decision:** build the level, wave and stage runners and the debug window now. Regions wait for playtest evidence.
- **Also asked for:** a reminder to take a screen recording whenever a decision is made, as documentation.

### 17. Runners and debug window, first version
2026-11-25 · **Built** · Code drafted by Claude, waiting for the owner's playtest
- **Built:** level, wave and stage runners in plain C#; one MonoBehaviour (`LevelManager`); the Level Debugger; Keep / Revert for
  assets changed during Play.
- **Left out on purpose:** allowed enemies, squads, signals, carry-over and kill count endings. They would be settings that do
  nothing until spawning exists.
- **Result:** 25 new EditMode and 3 new PlayMode tests pass. Not yet tried by hand.
- **Recording:** needed. The Level Debugger running the sample level with no enemies, as the "before" of spawning.

### 18. Spawning, first version: scripted squads, one gate, a shared pool
2026-11-26 · **Accepted** (build spawning next) · Owner. **Proposed** (the details) · Claude
- **Problem:** step 3 needs enemies to appear, but the director that decides *when* (threat, step 4) doesn't exist yet.
- **Decision:** each stage gets **scripted squads**: a squad and a time into the stage. That makes a level playable and fully
  designed by hand now; step 4 adds squads chosen by the director on top.
- **Allowed enemies:** a wave's roster, narrowed by a stage's list. An **empty roster allows nothing**, so a forgotten roster
  shows up as a clear refusal instead of silently letting everything in.
- **One gate** checks every request, including the debugger's: allowed enemy, the type's cap, the level's total cap.
- **Left out on purpose:** squad size ranges (a squad uses its formation's count), carry-over between stages, seeds,
  on-screen spawn zones. Spawning stays hidden off-screen, as in the sandbox.
- **Trade-off:** scripted timings are predictable. That is fine for a first playable level, and is what step 4 changes.
- **Built (2026-11-26):** `SpawnGate`, `SquadScheduler`, `EnemyRoster` (Core); `EnemyPool`, `EnemySpawner`, `EnemyDefinition`,
  `SquadDefinition` (Runtime); spawn section in the Level Debugger; warnings for squads that will be refused.
- **Result:** 13 new EditMode and 4 new PlayMode tests pass (EditMode 202/204 with the two old failures, PlayMode 31/31).
  The owner has added spawning to the GameDirector scene; how it plays has not been reported yet.
- **Recording:** needed. The Mines stage refusing a Chaser from the debugger, then allowing it with *Ignore allowed enemies*.

### 19. The stage asks for too much, and some of it does nothing
2026-11-26 · **Requirement** (the problem) · Owner. **Proposed** (a simpler stage) · Claude. **Superseded by 20** (the proposal; the problem stands)
- **Found by the owner while setting up a level:** *Role* (warm-up, peak...) only names a moment; what actually makes a
  warm-up or a peak is how many enemies come, when, and from which sides. A stage with an empty *Allowed Enemies* list
  and a scripted squad is confusing and easy to get wrong. Too many things to configure.
- **Checked in the code:** *Role* and the *Intensity* curve are only shown in the debugger and passed in events. Nothing in
  gameplay reads them. They were added for later steps (music, the director), which goes against the rule of decision 17
  ("no settings that do nothing yet"). *Allowed Enemies* and the wave *Roster* repeat what the squad list already says.
- **Lesson:** describing the pace with labels and curves came from the design document, not from building a level. The
  first attempt to build one showed it.
- **Proposed:** a stage is a timeline of squads and nothing else: length, whether to wait for a clear, and a list of
  "squad at time". Allowed enemies come from that list. Pace is *measured* and drawn by the debugger, not typed in.
- **Recording:** needed before anything changes: the current Stage inspector (all its fields) next to a level playing, as
  the "before" of this simplification.

### 20. A director, not a hand-made timeline
2026-11-26 · **Requirement** · Owner. Under discussion, nothing built
- **Rejected:** the timeline proposed in 19. "Not something where I configure the formation, position of formation,
  number of enemies." The director should pick enemies, formations, positions and amounts by itself, in real time.
- **What the designer configures instead (owner's list):** a credit cost per enemy and a credit pool that refills; a
  weighted pool of enemies with on/off toggles and limits; how a wave or stage ends (timer, or all enemies dead); maybe a
  minimum and maximum amount. Spawn points: designer-placed or found at runtime, still an open question.
- **Owner's questions:** should an enemy's cost change per wave (cheaper Chasers at a peak, so more come)? What are
  weights and unlock toggles? Can spawn points or lanes be set by a designer, or found at runtime?
- **Note for the case study:** a refilling budget was the first idea (3), replaced by "threat on screen" (5), replaced
  by a hand-made timeline (19), and now the budget is back, from the owner's research into how shmup directors are built.
  Going round in a circle like this is part of the story: what changed is that each step was tried against a real level.
- **Recording:** still the "before": the current Stage inspector and Level_SpawnTest playing.

### 21. Spawn rules at runtime, fixed cost, a director that can save
2026-11-26 · **Accepted** · Owner (answers Claude's questions on 20)
- **Spawn positions:** found at runtime from rules relative to the player, not placed in the scene. Owner: most enemies
  spawn "little outside offscreen"; how close is configurable. Expensive enemies (a boss costing 50) spawn far away, so
  the player gets a heads-up.
- **Cost:** fixed per enemy type. Stages change the budget and the weights, not the cost. Owner asked which other
  approaches exist; Claude listed per-stage cost multipliers, a cost per formation, adaptive cost, no credits at all, and
  threat on screen (5).
- **Saving credits:** yes, and it should be a setting, along with how fast credits are earned. Calm-then-burst versus a
  steady trickle becomes something a stage tunes.
- **Recording:** still the "before" of 19 and 20.

### 22. Design version 4: a credit director
2026-11-27 · **Proposed** · Claude, written from the owner's requirements in 20 and 21. **Superseded by 23** (changed by the owner's answers)
- **Design:** the director earns credits, plans a group (enemy by weight, formation and count from the enemy's own list),
  saves until it can afford it, and spawns it at a place found from rules relative to the player.
- **Removed from the stage:** Role, Intensity curve, Allowed Enemies, Scripted Squads; the wave Roster; `SquadDefinition`.
  Replaced by credits (start, per second, cap), spending (group size, longest wait, gap), max alive and one enemy list.
- **Proposed by Claude, not asked for:** *All cleared* merged into *Timer, then all dead*; a "variety" dip after each pick;
  *Longest wait* so saving can't stall a stage; formations and spawn distance stored on the enemy.
- **Set aside:** the threat model (7) and arena regions (14), until playtests give evidence.
- **Archived:** version 3.1 in `history/design-v3.1.md`.
- **Recording:** needed before building starts: the current Stage inspector and Level_SpawnTest playing (the "before" of 19 to 22).

### 23. Cost per level, a director that reads the player, then build it
2026-11-27 · **Accepted** (all points below marked Owner) · Owner. **Built** (version 4.1) · code drafted by Claude
- **Spawn positions:** at runtime is right (Owner). Spawn distance belongs on the enemy, but not as one rigid setting: an
  enemy may enter on screen from above or below the arena and fly in, or off-screen and move toward the player (Owner).
  Formations as a whole will be worked through once the architecture is settled (Owner).
- **Cost:** fixed per enemy, but **per level**, so levels can share costs or differ (Owner). Built as an Enemy Cost Table
  asset a level points at (Claude).
- **No cost per formation** (Owner): a group's cost is count × enemy cost. Formations of the same size and enemy cost the
  same. The director picks a formation to challenge the player, not to spend. This rejects the "cost per formation" idea
  Claude listed for later in version 4.
- **Read the player** (Owner): if the player stays at the top, crowd the top to force them down, and the same for the
  bottom. Owner asked whether to crowd a lane from both sides at once. Proposed and built (Claude): three height lanes,
  a favourite lane from recent time, a *Lane focus* per stage, and no pincer (one side of that lane stays open) unless a
  stage allows it.
- **Doing well = more to destroy** (Owner): a threshold, such as a kill spree, raises the budget, "not difficulty". Built
  (Claude): a streak of recent kills, ended by a hit, multiplies credits per second.
- **Group size** (Owner's question: tune after testing, or adapt to the player?): kept as a hand-tuned slider for now
  (Claude). Adapting needs measurements of how the player copes (how fast enemies die after arriving, close calls, hits
  and deaths); those come first, then the rule.
- **Longest wait is not a cooldown** (Owner asked): renamed *Patience*; the gap between groups is the *Cooldown* (Claude).
- **Kept, not merged:** *All cleared* stays its own end mode (Claude, reversing a v4 proposal).
- **Built (2026-11-27):** `SpawnDirector`, `GroupPlanner`, `CreditWallet`, `VarietyMemory`, `WeightedPick`, `LaneTracker`,
  `StreakMeter` (Core); `EnemyCostTable`, `PlayerWatch`, formation and entry lists on `EnemyDefinition`, the new
  `StageDefinition`; the spawner places by lane, side, entry and spacing; the Level Debugger shows credits, the plan, lanes
  and the streak. Removed: scripted squads, `SquadDefinition`, Role, Intensity, Roster, Allowed Enemies.
- **Not built yet:** entries from above or below; adaptive group size; what happens to credits when the player dies.
- **Result:**
- **Recording:** the "before" was recorded by the owner (scripted squads, Stage inspector). Needed next: the first
  playtest of `Level_SpawnTest` with the Level Debugger open, showing the plan, the credits graph and the lane line while
  you deliberately stay in the top lane.

### 24. Enemies arrive just off-screen, not a quarter of the ring away
2026-12-18 · **Superseded by 26** (the search for a hidden place) · Owner (problem, direction), Claude (cause, fix)
- **Problem (Owner, first tuning session):** enemies spawned very far away on both sides. The player had to fly
  towards one side to reach them, which carried them away from the other side. "Enemies closing in on the player should
  be the reason the player moves the ship, not the way where player moves the ship to reach the enemies."
- **Cause (Claude):** the spawner counted a spot as off-screen only if it was also outside the *boost* view (field of
  view 44 + 18 degrees), so nothing would pop in while boosting. The cylinder curves away from the camera, and its
  sides never leave that wider view, so no spot ever passed. Every group fell back to the other rule, "hidden in the fog
  more than 102 m from the camera": about 95 m along the ring, a quarter of the way round. With the normal view, the
  first off-screen spot is about 20 m from the ship.
- **Options:** spawn just off the normal screen (Owner's suggestion: less warning, the music will later announce
  intensity); keep a fixed distance per enemy (the *At Distance* entry already exists); lower Hidden Beyond Distance.
- **Decision:** a setting on `SpawnPlacement`, *Hide From Boost View*, **off by default**: groups arrive just past the
  screen edge as it is at that moment. Everything else unchanged, to feel the effect on its own (Owner).
- **Trade-off:** while boosting the view is wider, so spots near the edge count as on-screen and groups spawned then
  go far again; a group spawned just before a boost may pop in at the edge of the widening view.
- **Result:** better at first ("feels better and tighter", Owner), but not solved: on 2026-12-22 the owner still saw enemies
  far away and on one side. Measured then: median 35 m away, up to 107 m.
- **Recording:** before: play `GameDirector` with the setting **on** and show a group arriving far away and the ship
  chasing it; after: the same with it off.

### 25. A director timeline you can read without the text
2026-12-18 · **Accepted, built, not tried in Unity** · Owner (problem, requests), Claude (cause, design)
- **Problem (Owner, first tuning session):** the Level Debugger graph didn't explain itself. Orange vanished under
  cyan, the spawn ticks couldn't be seen, nothing was labelled, so the text below it had to be read to know what was
  happening. "It's not serving its purpose entirely."
- **Cause (Claude):** both lines were fractions of a limit with no scale; ticks were thin white lines under the
  lines; the graph cleared at every stage, so a run's rise and fall never showed.
- **Decision:** two charts on one time axis, kept for the whole run (Claude proposed; Owner accepted and added two
  requests):
  - Credits with the **cap** and the **next group's price** dashed: it buys when the credits reach the price.
  - A **strip** of what the director is doing (saving, cooling down, full, no place, stuck, stopped).
  - **Enemies alive** in real numbers, falling as they die (Owner), the **limit in force**, with a marker and the
    new value where a stage changes it (Owner), and a bar per group, sized and coloured by enemy type.
  - Stage boundaries with names, seconds along the bottom, a "last 60 s" toggle for long runs, and a legend.
- **Trade-off:** a 10-minute run squeezed into one window gets dense; the toggle is the answer for now.
- **Follow-up (Owner, same day, after seeing it work):** the controls regrouped by purpose, nothing added or removed
  except Restart wave (Owner asked "if it's possible"; it jumps to the wave's first stage): Jump to at the top right
  beside the run's status; then the timeline; Enemy spawning; Stage and wave (Skip / Finish / Restart in two matching
  rows); Run and time (restart, fail, clear enemies, pause, game speed); Spawn a group now; Log. Titled, spaced boxes,
  so the titles are what you scan for.
- **Result:** the owner checked the timeline in play (2026-12-18): "looks good and better now".
- **Recording:** before: the old graph during a stage (the owner's screenshot of 2026-12-18 shows it); after: the new
  one over a whole SpawnTest run.

### 26. Both sides, closer, and enemies that materialise
2026-12-22 · **Accepted, built, not judged in play** · Owner (problem, direction, the effect), Claude (causes, rules)
- **Problem (Owner):** enemies "often spawn very far away and towards one side... the challenge should be both sides."
  The boost exists to escape when crowded from both directions, and that rarely happened.
- **Cause (Claude):** the no-pincer rule of decision 23 made each new group keep the lane's side *and renew it*, so in
  stages without pincers one side could win for ever. Other sides were coin tosses, and crowded groups were pushed out by
  up to 96 m.
- **Decision:** the side that has had less lately gets the next group; the no-pincer rule changes the **lane**, not the
  side (this replaces that part of 23); groups appear just off the normal screen or wait; each enemy forms out of cubes,
  harmless and still, before the group wakes up together.
- **Trade-off:** the director sometimes waits for room; a ship at constant full speed still outruns what is behind it.
- **Result:** measured by script, fighting in one area: distance when a group wakes up 35 → 21 m, longest run on one side
  7-9 → 2-3 groups, enemies on both sides at once 53% → 69% of the Peak. Play: not judged yet.
- **Recording:** before and after are in `Docs/DevLog/06-enemy-spawning/media/`. Full story: that folder's `log.md`.

### 27. The director waits while the player has no ship
2026-12-24 · **Accepted, built, not judged in play** · Owner (the rule), Claude (credits and cooldown wait too)
- **Problem:** the next ship now takes 5 s to come (dev log 03, decision 7). Open decision 1 of the design asked what the
  director does then; until now it kept going.
- **Decision (Owner):** no enemy spawning while there is no player. Enemies already there carry on with their movement.
- **Detail (Claude):** it saves no credits either and the cooldown stands still. *Other option:* keep saving; then the pause would
  end with several groups in a row, just when the player is back.
- **Trade-off:** the stage's clock keeps running, so a stage with a death in it brings about 5 s less of enemies: dying makes a
  stage slightly easier. A group that was already forming at the hit still finishes.
- **Result:** in a scripted run no group came and the credits stood still from the hit until the ship was back. Play: not judged yet.
- **Recording:** before: `Docs/DevLog/03-player-death/media/11-yellow-core-scripted.mp4`; after: `12-next-ship-forms-scripted.mp4` there.

### 28. The director never eases off for a struggling player
2026-12-29 · **Requirement** · Owner
- **Problem:** in a review of the director, Claude listed "it never eases off when the player struggles" as a weakness and asked
  whether it should.
- **Options:** ease off while the player struggles (as Left 4 Dead's director does with its pacing); leave it to a difficulty mode (Claude's pick); never.
- **Decision (Owner):** it doesn't have to: "the player keeps retrying and improving." The game is about a skill built through
  repeated play, so the level stays as hard as it was designed.
- **Consequence:** of the design's idea *Adaptive group size* (section on later ideas), the "smaller when struggling" half is
  dropped. The wait while the player has no ship (27) stays: it is there because there is nobody to fight.
- **Trade-off:** a weaker player can get stuck on a stage; only practice, or a difficulty mode if one is built, helps.
- **Result:** open.
- **Recording:** none needed, nothing changes in play.

### 29. The test level becomes Level 1
2026-12-29 · **Requirement** · Owner
- **Decision (Owner):** `Level_SpawnTest` (the `ST_` stages) is the test level, and is made Level 1 once it feels solid.
- **Consequence:** tuning it is work on the real level, not throw-away work.
- **Result:** open.
- **Recording:** a full run of it as it is now, before the next tuning changes (`GameDirector` scene, Level Debugger open, from
  WarmUp to the end of Rest).

### 30. Close calls that make every tool worth using, never forced
2026-12-29 · **Requirement** · Owner
- **Asked for:** an intense, skill-based shooter that is challenging even on easy. Challenging means the player is put in situations
  where all their tools (movement, boost, shockwave, shooting, and what is added later) are worth using.
- **Limit (Owner):** nothing is forced and nothing is tracked: a skilled player may never use the shockwave. The situations matter, "close calls".
- **Proposed (Claude, not agreed):** *situations*: named combinations of enemies that the director can buy like one group and a stage
  can switch on, such as "both sides at once".
- **Result:** open.

### 31. Three modes from one set of stages
2026-12-29 · **Requirement** · Owner
- **Asked for:** Easy, Experienced and Hard, with the same configuration of waves.
- **Proposed (Claude, not agreed):** a mode multiplies the stage's numbers (income, limits, cooldown); stage order and lengths, enemy
  speed and enemy health stay the same.
- **Result:** open.

### 32. See a level's intensity before playing it
2026-12-29 · **Requirement** · Owner (the idea: process the set-up into a curve, without the player or with an average one)
- **Problem:** a level can only be judged by playing it.
- **Proposed (Claude, not agreed):** play the level many times without graphics, using the game's own director code and an average
  player, and draw the average and the spread. Also: a stage whose pressure rises or falls from start to end.
- **First evidence:** a separate script (a simplified copy of the rules, assumed kill times, no kill streak, 1,500 runs) gave for
  `Level_SpawnTest` a flat line inside each stage: about 6 in WarmUp, 15 in Mines, 39 in Peak (cost of the enemies alive).
- **Trade-off:** it shows the planned pressure, not how it feels.
- **Result:** open.

### 33. What the kill streak is for, and making it work in every stage
2026-12-29 · **Accepted, not built** · Owner (the purpose), Claude (the cause, the fix)
- **Purpose (Owner):** the streak earns the director more credits because "a slow push of enemies will break the game play loop and
  suddenly slow the player's engagement", and the next push then feels less challenging and rewarding.
- **Problem (Claude):** it needs about 20 recent kills, and calmer stages don't send that many. Simulated (see 32): on 0% of
  WarmUp, 2% of Mines, 85% of Peak, and 99% of Rest, because it carries over from Peak.
- **Decision:** the streak stays. It switches on when the player kills most of what that stage sends, and is cleared when a rest begins.
- **Trade-off:** "most of what the stage sends" needs a tuned share instead of one fixed number.
- **Result:** open.

### 34. A Level Plan window, and comparing a real run with it
2026-12-29 · **Requirement** · Owner
- **Asked for:** its own window, *Level Plan*, separate from the Level Debugger, showing the stages and one curve per difficulty mode,
  redrawn when a stage changes. A *Compare* button on the Level Debugger sends the current run's curve there, drawn over the mode that was played.
- **Changes:** Claude had suggested a tab inside the Level Debugger; the owner chose a separate window.
- **Consequence:** the modes (31) must exist before the window can compare with the right one.
- **Result:** open.

### 35. Built: a stage can build up
2026-12-29 · **Accepted, built, not judged in play** · Owner (agreed), Claude (the idea)
- **Problem:** the income is the same from the first to the last second of a stage, so a rise had to be made of several stages.
- **Decision:** *Pressure At Start* and *Pressure At End* on each stage. 1 and 1 plays as before; no stage uses it yet.
- **Learned while testing:** a small ramp hardly shows. Every stage already fills up during its first seconds, and enemies take time
  to die. Peak on Experienced, cost of the enemies alive in its first / middle / last third: even 42 / 51 / 53; 0.6 to 1.4: 38 / 49 / 54;
  0.3 to 1.7: 31 / 46 / 54. So 0.3 to 1.7 is the better first try.
- **Correction to 32:** the first rough script called Peak "flat at 39". The game's own director, with the streak, gives the numbers above.
- **Result:** simulated only (150 runs with the game's own director; every enemy type lives a guessed number of seconds). Play: open.

### 36. Built: the streak asks for a share of what the stage sends
2026-12-29 · **Accepted, built, not judged in play** · Owner (purpose, 33), Claude (the rule)
- **Before:** 20 recent kills in every stage. Simulated: on for 0% of WarmUp, 2% of Mines, 85% of Peak, 99% of Rest.
- **Now:** kills count by what the enemy costs, and must reach 70% of what the stage earns in 8 s. Only the player's own kills count.
  *Streak Counts* on a stage switches it off; it is off for Rest.
- **Trade-off:** *Streak Kills* on the level is gone, replaced by *Streak Share*. A fast player now also gets more enemies in WarmUp and Mines.
- **Result:** simulated on Experienced, a fast player: 36% of WarmUp, 59% of Mines, 80% of Peak, 0% of Rest; enemies living 2.5 times as
  long: 44%, 29%, 57%, 0%. (The "before" numbers come from the simpler script.) Play: open.

### 37. Built: Easy, Experienced, Hard
2026-12-29 · **Accepted, built, not judged in play** · Owner (three modes, one set of waves), Claude (the numbers, how)
- **Decision:** a mode is an asset that multiplies the stage's numbers and sets the ships. It wraps the stage between the asset and the
  director, so no rule of the director has an "if hard" in it.
- **Other options:** three copies of every stage (each tuning change made three times); changing enemy speed or health (what is
  learned on Easy would no longer be true on Hard).
- **Hard closes one height from both sides in every stage** (Pincers: Always), even in WarmUp. Claude's reading of "allowed more often"; easy to change.
- **Trade-off:** three modes to tune. Until scores are kept per mode, all modes share one best score.
- **Result:** simulated average in Peak: 34 / 48 / 62. The real scene started on Hard with 2 ships and 1.3 times the income. Play: open.
- **Recording:** the version before 35 to 37 is commit `485e173`.

### 38. Built: the Level Plan window
2026-12-29 · **Accepted, built, not used for a real level yet** · Owner (the window, one curve per mode, Compare: 32, 34), Claude (how)
- **Built:** *Cylinder Shooter > Director > Level Plan*. One line per mode, redrawn about a second after a stage, wave, cost or mode
  changes; the line from before the change stays in grey; *Compare this run with the plan* in the Level Debugger draws a real run on top.
- **The line is called tension:** what the enemies alive cost together. "Pressure" is what a designer sets on a stage.
- **How it works (technical):** `LevelSimulator` plays the real level with the real director, and stand-ins only for enemies and
  player. That is possible because the director never asks Unity for anything: it is given the time and only knows interfaces. A second copy of the
  rules (like the first script in 32) would drift away from the game.
- **Lined up by stage, not by second:** a stage that waits for a clear is longer in one run than in another; averaged by the clock, one run's
  Peak would mix with another's Rest. Each stage is stretched to its designed width. Cost: a slow stage looks as wide as a fast one, so the table shows the real seconds.
- **The same measuring for plan and play:** `TensionRecorder` watches both, so a gap between the lines is never a difference in measuring.
- **The same dice every time** (fixed seeds): a line that moved, moved because of the design, not because of luck.
- **Doesn't freeze the editor:** 100 runs of the test level take about 0.09 s; the work is cut into pieces of 8 ms per editor frame. On the main
  thread, because other threads may not read Unity's assets.
- **Trade-off:** the plan has to be told how long enemies live, and that is a guess (Chaser 3.5 s, Bomber 5 s, the others 6.5 s). A real run
  measures it, and *Use the times of my run* takes it over. The stand-in player keeps up with every mode and never loses a ship.
- **Found with it:** `GameDirector` has 5 enemies placed by hand (2 Chasers, 3 Drifters) that the director doesn't know. A stage that waits
  for a clear waits for them too, so WarmUp can't end until they are gone. The window says so when it happens. Not changed: the owner decides.
- **Result:** checked in the real editor with a script: change, redraw, play, compare. Whether it makes designing easier: open.
- **Recording:** `media/38-level-plan-window.png` (Peak changed from even to 0.3 to 1.7; the white line is a test run nobody steered). Still to record: a run really played on top of the plan.

### 39. Situations first, enemies second
2026-12-29 · **Accepted, built, not played by hand** · Owner (the idea, the eight situations, the staircase), Claude (the plan and how)
- **Problem (owner):** "the pressure really isn't being consistent", enemies sometimes far away, "everything is too configurable", and it is hard to ideate a level.
- **Options:** fixed recipes per situation (Claude, dropped); a line of tension the director must hold (Claude, tried in a copy, not used);
  pick a situation, then its strength from the credits, then the enemies and formations (owner).
- **Decision:** the owner's. A stage lists situations. The director picks one (rarely the last one again), makes it as strong as the pressure asks and
  the credits allow, and fills it with the stage's enemies. The same situation looks different each time. It never saves up for a big one: a smaller one comes now.
- **The eight:** pressure left, right, both equal, both more left, both more right, Chasers, block space, bullet hell.
- **Rejected by the owner:** "at most two situations at once", "neither side may stay empty", "one lane always open", "Breath starts on time".
- **How it works (technical):**
  - A situation asks for a **job** (chase, block, shoot), not for an enemy. Each enemy has its jobs, so a new shooter joins the bullet hell by itself.
  - The **staircase is a formation**, a grid with every row shifted by 1.4 m (what a row flies in 0.2 s), not five groups sent 0.2 s apart: each group is
    placed from where the ship is at that moment, so five groups would lose their shape as soon as the player moves. It still forms row by row.
  - Both sides are sent in turns, so an attack from both sides really comes from both at once.
  - A stage without situations plays exactly as before: `Level_SpawnTest` stays for comparing.
- **Went wrong and fixed:** bullet hell first came with one Gunner on screen, because a pack was a row that drifts in slowly; now they are above each other.
  A column of 19 Chasers was taller than the arena and the whole group was lost; now as many come as fit. A group without a place was dropped; now it gets a second try after the others.
- **Trade-off:** only the Chaser chases, so a Chaser situation is always Chasers. Gunner and Spitter may now be 8 at once, the Lancer 4 (3, 4 and 2 before); the old stages have their own limits.
- **Result:** simulated with a stand-in player (40 runs, two player speeds): less than 3 credits of enemies alive 0.3 to 0.5% of WarmUp (old level 8 to 16%) and never in the second
  stage (old 3%); the same 2% in Peak, which waits for a clear. The levels also have different numbers, so this is not the situations alone. How it feels: open.
- **Recording:** `media/39-situations.png` (by script: bullet hell twice, both sides more right, Chasers). Still to record: a Peak with a quiet screen in `Level_SpawnTest` (the old way), then
  the Peak of `Level_Situations`.

### 40. The next situation arrives as the last one is being cleared
2026-12-29 · **Accepted, built, not played by hand** · Owner (the rule), Claude (how it is measured)
- **Need (owner):** B is spawned just off-screen while the player clears A and replaces its pressure. A gap in between is boring; once in a while is fine.
- **Decision:** B comes when 45% of A is left, times the stage's pressure, or after 9 s divided by the pressure, whatever is left.
- **How it works (technical):** "cleared" is counted in credits killed since A arrived, not in enemies alive. Otherwise one Lancer the player leaves alone would hold up everything.
- **Trade-off:** a slow player gets the next one after the time limit instead of at once. The credits saved meanwhile make it bigger, so it is not an easing off.
- **Result:** the owner's first run (2026-12-29): Peak stayed far below the plan and the credits stood at their cap. Changed in 41.

### 41. Saved credits hurry the director; a busy screen lets it save
2026-12-29 · **Accepted, built, not played again yet** · Owner (played it, showed the graphs), Claude (cause and fix)
- **How it was:** the next situation waited for 40, however much was saved.
- **Noticed:** in the owner's run the credits stood at 60 of 60 for most of Peak, tension averaged 29 where the plan said 111, and each Peak ended with about 17 to 25 s of
  "stopped buying".
- **Cause:** (1) a player who clears everything has to finish each situation before the next one, while the credits can't grow past the cap and are lost. The stand-in player
  always leaves enemies alive, so the plan didn't show it. (2) Peak waited for a clear, and the 5 enemies placed by hand in the scene count as well.
- **Tried first:** the fuller the wallet, the sooner the next one, from the first credit on. Simulated: a situation every second, too small to recognise. Not used.
- **Decision:** above half a wallet the director waits less, and with a full one not at all. While the screen is busy it saves for the strength it wants; when the screen empties it
  sends what it can afford now. Peak ends on time (45 s) and flows into Rest. Peak earns 8 credits per second instead of 10, because none are lost any more.
- **Trade-off:** what is left of Peak is fought in the first seconds of Rest, and a player slower than about 10 credits per second is overrun at the end of Peak.
- **Result (simulated, 30 runs, the owner's measured enemy lifetimes):** wallet full 25% of Peak before, 0% after; Peak rises from 61 to 94; a situation of about 29 credits every
  2 s; no quiet end. Played by hand: open.
- **Recording:** `media/41-before-full-wallet.png` (the owner's run before the change). Still to record: the same graph after it.

### 42. A column that is too tall
2026-12-29 · **Accepted, built with 39** · Owner (asked not to drop it), Claude (how)
- **Need:** 19 Chasers above each other are taller than the arena; at most 7 fit. Dropping the group loses its pressure.
- **Decision:** the column takes the 7 that fit, and the credits of the other 12 buy more groups on the same side: another column, a wave, a line or a grid.
- **Why not always one wave of 19:** the same credits, not the same pressure. A column closes nearly the whole height at once; a wave of 19 is about 32 m long and flies past in about 5 s.
- **Result:** a full Chaser attack with a full column reaches 95% of its strength, without one 92% (400 tries).

### 43. Six more waves: intense and release
2026-12-29 · **Accepted, built, not played** · Owner (the pattern), Claude (what is in each stage, the numbers)
- **Need (owner):** after the opening, which ends intense and release: intense x2, release, intense x2, release, intense x3, release.
- **Decision:** in `Level_Situations` (the old `Level_SpawnTest` has no situations and stays for comparing). "x2" is two intense stages in a row, 35 s each. Every intense stage asks for something else:
  Sides, Walls | Bullets, Hunt | Crossfire, Crush, Finale. The whole level lasts about 7 minutes. All releases share one 18 s stage, `SIT_Release`.
- **Why not Peak seven times:** the same mix of everything every time would have no character; the weights of the situations give each stage one.
- **Changed while tuning:** releases of 12 s were still full of what the intense stages left, so 18 s; the run of three earns a little less than first planned.
- **Trade-off:** a player who destroys about 10 credits per second is overrun in the Finale, and the release after it never gets quiet for them.
- **Result (simulated, 20 runs, the owner's enemy lifetimes):** tension at the end of each run of intense stages: 93, 72, 91, 95; releases fall to 3 or 4. Played by the owner the same day: "relatively a more fun play now". One
  player, one opinion, no measurements of that run yet.
- **Recording:** the Level Plan window with the whole level, then a real run on top of it.

### 44. Three known weaknesses, and when each is dealt with
2026-12-29 · **Accepted** · Claude (listed the weaknesses), Owner (what happens with each)
- **Chaser attacks feel alike**, because only one enemy type chases. Left alone: more enemy types will fix it.
- **The director has no memory of the story:** situations are picked by chance, so nothing builds up on purpose. To be considered for the next version of the director.
- **Hard on slower players:** simulated, a player who destroys about 10 credits per second is overrun in the Finale. This is a test level. Getting the player into the game step by
  step is part of level design, so it is done when the real levels are made. The director still never eases off.
- **Result:** open.

---

## Template

```
### N. Title
date · **Status** · Who
- **Problem:** what was wrong or needed
- **Options:** what was considered
- **Decision:** what was chosen, and why
- **Trade-off:** what it costs
- **Result:** what actually happened (measured or seen), once known
- **Recording:** file name, or what still needs recording
```
