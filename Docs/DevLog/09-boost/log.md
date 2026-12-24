# 09. Boost: a gauge round the ship, ramming, a shock cone

Goal: better feedback for the player: see how much boost is left, and see the ship itself in a busy fight.

## Requirements

2026-12-23 · Owner
- The boost is a **bar**, but "around the player", so it is also "a visual helper to see player through all the
  enemies/explosions and ui happening on the screen".
- "Just half a circle, the more the player uses the boost, the emptier it gets. A thin line when empty, thickness represents
  how much of the boost is there."
- Boost gets the player away from enemies, or to enemies on the other side before the chain breaks.
- While boosting the ship is **invincible** and **destroys enemies by flying into them**.
- Kills while boosting **refill** the boost and make a **larger explosion at the end** of it. Afterwards it recharges.
- "Is there something unique we can do to make it ours, a new design choice? And not just resogun style?" From now on
  Claude suggests "stupid ideas" with every feature.

## How it was

- One press gives a fixed 0.6 s burst at up to 1.8 times the normal speed, then 2 s of waiting. It can't be held or stopped
  early, there is no amount left, and nothing on screen shows when it is ready.
- The ship isn't invincible while boosting: touching an enemy costs a ship. Crashes give no score.

## Decisions

### 1. What makes it ours
2026-12-23 · **Owner chose the scrap plough and the credit** · Ideas by Claude, shown in an animated mock-up.
- **The gauge is made of cubes**, and the cubes of rammed enemies fly into it to refill it.
- **Scrap plough:** the cubes of rammed enemies pile up on the ship's nose; when the boost ends they are fired forward.
  The bigger the pile, the bigger the blast.
- **Strike:** ramming a whole formation in one boost, like bowling, fills the gauge completely.
- **Credit:** boosting on when empty spends the score bonus.
- **Lap:** boosting once round the whole ring sets off a blast all the way round.
- **Silly:** the gauge is a smile that turns into a frown when empty; the ship honks; a boost started with an empty gauge
  only coughs out one sad cube; the last rammed enemy stays on the nose as a hood ornament.
- **Result:**

### 2. The gauge is thin and see-through
2026-12-23 · **Owner**, after the first mock-up: "too thick. It should be transparent and minimal. It should be thicker than
when empty, not this thick though." Second mock-up made (line or tiny cubes). Which of the two: open.

2026-12-23 · **Owner**, after the second mock-up: "i do not see it getting filled. can't tell empty vs filled", "the circle has
to cover the ship even with boost on. the boost ignition shouldn't be outwards."
- **Cause (Claude):** only the thickness changed, by a few pixels over the whole line, so there was nothing to compare it with.
- **Change (Claude, third mock-up):** a faint hairline always shows the whole half circle; the brighter, thicker part on top is
  what is left. It shrinks from both ends toward the top, and gets thinner, as the boost is used. The circle is bigger, and the
  flame and the scrap pile stay inside it.

2026-12-23 · **Owner**, after the third mock-up: "make it load from left to right", the fill "should be more subtle", "or just use
two colors for fill and empty, instead of thickness."
- **Built from this one** (owner, 2026-12-23: "Build it").
- **Change (fourth mock-up):** one thin line of the same thickness everywhere, in two soft colours: cyan for what is left, grey for
  what is used. It fills from left to right and empties back to the left. This replaces the changing thickness of the first
  request and the shrinking from both ends.

### 3. How fast it refills
2026-12-23 · **Accepted** ("Build it") · Target: owner: very slow, faster when a bonus is maintained, about 6 to 7
boosts in 20 minutes "at 2x bonus and grown casually". Numbers: Claude.
- **Refill per second = bonus / 360.** A full gauge takes 6 min at 1.00x, 3 min at 2.00x and 2 min at 3.00x, where it stops
  getting faster (the bonus has no cap, the refill needs one).
- 20 minutes at a steady 2.00x = 6.7 refills. A run of 10 minutes gives half of that. The run starts with a full gauge.
- **A full gauge lasts 4 s** (about 160 m; half the ring is 188 m) and can be spent in pieces. This matters: today the boost
  is ready every 2.6 s and is the way out when both sides close in (dev log 06).
- **Each rammed enemy gives back 2%, at most 25% per boost** (owner: "just a little more than how much it would have").
  *Superseded the same day:*
- **0.5% per enemy, at most 5% per boost** (Claude, after the first scripted run). With 2%, a script rammed 29 enemies in its
  first boosts and the gauge was still at 95%: enemies come in formations, and flying through ten of them takes about half a
  second (12.5% of the gauge) but gave back 20%. Boosting was free, so "6 to 7 boosts in 20 minutes" would never have held.

### 4. Credit: what boosting on empty costs
2026-12-23 · **Accepted** · Idea and numbers: Claude
- An empty gauge stops the boost. Pressing again boosts on credit: the bonus drops by 0.30x per second, down to 1.00x, where
  it cuts out. The second press is there so nobody burns the bonus by accident.
- A lower bonus also refills the gauge more slowly, so credit costs twice.
- **Result:**

### 5. Details decided while building
2026-12-23 · **Claude**, open to change
- *(Superseded by decision 6: there is no blast any more.)* **No rammed enemy, no blast.** Otherwise tapping the boost would be a free bomb. One enemy gives a blast of 3 m, each further
  one adds 0.5 m, up to 9 m. Enemies caught in the blast count as the player's kills.
- **A rammed enemy is a kill**: it scores, keeps the bonus and counts toward power-ups. A normal crash still gives nothing.
- **A tap boosts for 0.2 s.** With less than that in the gauge it counts as empty, so a press goes on credit.
- **Tough enemies** (Lancer, Gunner, Spitter) are gone in one ram. A rammed mine goes off as if it was shot. Enemy shots are
  swept away, but add no scrap.
- **0.25 s of protection after a boost**, and the ship goes on ramming in that time. The first version stopped ramming at
  once, but the ship is still fast then: enemies it hit were destroyed as crashes, without score (a test found it).
- **The boost flame is shorter**, 2.6 m to 1.1 m, but wider and brighter, so it stays inside the circle.
- **The roll** takes its 0.6 s at the start of a boost and is always finished, otherwise a tap would snap the ship back upright.

### 6. The ship as a weapon: a bigger flame and a tip that builds up
2026-12-24 · **Owner**, after playing the first version (screenshot): "the ignition while boosting should be bigger, its a
powerful blast forwards. and the tip, i also want to exploding build as it rips through the air. it's like the ship itself
became a super weapon."
- **How it was:** the boost flame had been cut from 2.6 m to 1.1 m to stay inside the gauge (decision 5), so the boost lost its
  power. In front of the nose there was nothing until an enemy was rammed.
- **Proposed (Claude), shown in a mock-up, not built:** a much bigger flame with a burst when it lights, and the gauge's circle
  grows during a boost so the ship and flame still fit inside. Three tips: **A** shock cone, **B** chain of small explosions,
  **C** comet (the ship wrapped in fire). All build up the longer the boost lasts.
- **Owner chose A**, 2026-12-24: "A feels the best as it increases with distance/boost used". Also: "i don't want the explosion
  when it comes to the halt", the enemy debris "just falls down or takes the momentum and falls away, just few particles. Most
  would fly away from the force. Just a cool cherry on the top", and "lets also not increase the ui ring", the flame as big as
  it was before "just the color changes. and maybe slightly bigger".
- **Built:** the end blast is gone; ramming is the only way the boost destroys. The gauge keeps its size, so the flame reaches
  out of it again (replaces that part of decision 2). Flame 2.7 m, up to 15% bigger at full build-up, blue at the start and
  white at the end. The cone has four layers and is full after 45 m of boosting (a bit over 1 s). Each rammed enemy leaves one
  cube on the cone, at most 12; at the end those fly on and fall.
- **Tried first and changed (Claude, from the scripted films):** 90 m to full: most boosts last about 1 s, so the cone was hardly
  seen. Debris thrown 5 times harder forward: it flew along with the ship and hid it, so now it is thrown 3.5 times harder
  outward, off the path. A bright flame: it was white from the start, so the change of colour couldn't be seen.
- **Result:** in the scripted flight 41 enemies rammed, none destroyed by the end of a boost, no ship lost. Feel: open.

### 7. The cone gets small and round, and follows the nose
2026-12-24 · **Owner**, after playing decision 6 (screenshot, `media/07-big-cone-in-play.png`): "whats the white square at
center? aalso the the > are too big. keep it small and curvier, going across the shaape of the ship's tip instead. more
naturaal and realistic."
- **How it was:** four ">" layers of nearly straight lines, together about 4 m high in front of a ship 2.2 m long.
- **The white square:** meant by Claude as the white-hot point the layers come from. It was drawn as a plain square that grew to
  about 0.8 m, so it looked like a stray block. Removed.
- **Fixed (Claude):** one small wave, round at the tip, that follows the nose and streams back along the hull, with a faint glow
  between the two and a second, fainter wave just in front at a higher build-up. It is about 1.1 m long. It still grows with
  the distance boosted and its tip still turns from cyan to white.
- **The caught cubes** went with it: 8 instead of 12, half the size (0.1 m, like the ship's own), unevenly along the curve.
- **Seen in the scripted films and fixed:** the wave touched the ship's outline and blended into it (moved 8 cm out); it hung next
  to the ship as a loose ")" when the ship turned round after a boost (now it fades out in a turn); it stayed low while the ship
  rolled upside down at the start of a boost (now it follows the roll, because the nose is 0.1 m below the ship's middle).
- **Result:** in the scripted film it stays on the nose while boosting, rolling and turning. Feel: open.

### 8. The flame becomes burning gas, and the ship leaves vapour behind
2026-12-24 · **Owner**, after playing decision 7 (screenshot, `media/09-solid-flame-in-play.png`): "this shape is just solid, when
it reaches its max shape it is like that until the ship slows down. it's ignition,, enery vapours,, keep it hyper realistic. the
art style for models, city is fine, the effects lets try to keep it realistic, the physics too. maybe a color or streaks left
behind because of the speed."
- **New art rule (owner):** models and the city stay voxel; effects and their physics are realistic.
- **How it was:** the flame was a stepped block mesh with six flat colour bands. Only the bands' brightness flickered; nothing in it
  moved, so at full size it was a solid shape. It left nothing behind.
- **Fixed (how: Claude):**
  - **Flame:** a white-hot core that narrows and tears, shock diamonds (the bright knots in a real rocket flame) and a ragged
    blue edge. The gas streams back at 12 m/s, 20 m/s at full build-up. No two frames are the same.
  - **Vapour:** above cruise speed the engine leaves gas in the air. It glows blue, cools down, spreads and breaks into threads.
  - **Streaks:** a thin line of vapour from each wing tip, like on real aircraft. They twist when the ship rolls.
  - **Lean:** in a climb or a dive the flame leans along the path flown, into its own trail.
  - The **shock cone** isn't made of blocks any more either: sharp on the outside, soft inside, with air streaming along it.
- **Tried first and changed (Claude, from the scripted films):** vapour too thick and even, it looked like a blue tube; every puff
  with its own random push gave a zigzag; the streaks looked like cables; a core so white that the diamonds couldn't be seen; a
  trail that ended in a straight cut when the ship turned round.
- **Not changed yet:** the other effects (enemy pulses, death fireball, shockwave, beams) are still blocky or simple. Open.
- **Result:** in the scripted film the flame changes in every frame and the trail follows climbs and turns. Feel: open.

## How it works (technical)

*Decision 8. What is new:*

- **One temperature decides the colour.** Core, edge and diamonds each add heat; the sum picks deep blue, cyan or white. That is how
  real flames work, and it means the parts can't clash.
- **The gas moves by adding up metres, not by time x speed.** With time x speed, changing the speed after ten minutes would make
  the whole pattern jump. The script adds up the metres flown and sends one number to the shader (the program on the graphics card).
- **The diamonds don't stream back.** In a real engine they are standing pressure waves: the gas races through them. Their distance
  comes from the size of the nozzle.
- **The vapour is a list of puffs with physics** (`VapourTrail`, plain C#, tested). Each puff is thrown backward, stopped by the air
  and spreads with the root of its age (fast at first, then slower). The movement is worked out exactly, so the trail is the same
  at 30 and at 120 frames per second (a test checks it).
- **Why not Unity's TrailRenderer:** it colours a trail by its length, so a trail that gets shorter would light up again, and its
  points stand still, while gas has a speed of its own.
- **What it costs:** three more draw calls (orders to the graphics card) while fast: vapour and two streaks. The flame was there already. No objects or garbage
  made while playing: the list and the mesh have a fixed size. The cost to watch is overdraw (see-through pixels on top of
  others) of the vapour. Not measured in a build yet.


*Decision 7 changed the shape of the cone. What is new:*

- **The curve is a parabola** (how far back = height x height / (2 x roundness)). A straight line can only make a ">"; a parabola is
  round at the tip and gets flatter further back, like the air in front of a blunt nose. One number sets how round it is.
- **The line is equally thick everywhere** because the distance is divided by how steep the curve is at that point. Without that, a
  line gets thicker where it is steep.
- **It costs less:** the see-through square went from about 27 to 3 square metres, so far fewer pixels are drawn twice.
- **The test uses the real ship:** it checks each caught cube against the ship's voxel file, not against a guessed box.

*Decision 6 replaced the plough and the blast described further down. What is new:*

- **One number drives everything:** `BoostHeat` (0 to 1) grows with the metres flown, not with time, so a boost that is stuck
  turning round doesn't build up. The flame and the cone both read it, so they can't get out of step.
- **The cone is worked out by its shader** on one flat square: for each block it asks "am I on the line of layer 1, 2, 3 or 4?".
  No particles and no mesh: one draw call, switched off when not boosting. The cost is overdraw (see-through pixels drawn on
  top of others) in a square of about 5 x 6 m. A particle system would have been simpler to make, but harder to keep sharp.
- **The gauge, the cone and the ship don't share a size.** The cone sticks out of the gauge at full build-up.

- **A tank instead of a timer.** `BoostTank` keeps one number (0 to 1) that drains while the button is held and refills
  otherwise. Holding, tapping and credit all come from that number. It replaces `BoostAbility`, which only knew "ready,
  active, waiting".
- **Credit asks an account.** The ship knows only `IBonusAccount` ("how much is there, take this much"), not the scoring. The
  bonus is counted in whole kills (0.01x each), so a frame's share of 0.30x per second is less than one step; the rest is
  remembered for the next frame. That way the price is the same at 30 and at 120 frames per second.
- **Ramming is its own cause.** Everything destroyed says why (`DestructionCause`). `Contact` gives no score on purpose, so
  `Ram` was added, and one place (`IsKill`) decides what counts as a kill.
- **The hit test is the old one.** `PlayerContact` already tests the whole way the ship flew in a frame (swept: at 40 m/s it
  moves a third of a metre per frame, more in a slow one). While boosting it only uses a bigger radius (1.8 m) and calls
  "rammed" instead of "crashed".
- **Protection is renewed all the time**, 0.25 s ahead, because nobody knows how long the button will be held.
- **The scrap is one baked mesh** (36 cubes at first, 12 now). The script sends the shader a number and the shader shrinks the cubes that
  aren't there yet to nothing: one draw call (one order to the graphics card) and no objects made while playing. When it
  fires, the same positions go to the shared debris system, so the cubes fly from where they were seen.
- **The gauge is drawn by its shader**: a flat square where each pixel works out its distance to the centre. Smooth at any
  zoom. It is drawn on top of everything, because it also has to show where the ship is.
- **Alternatives not taken:** a UI Toolkit gauge would have to chase the ship's place on screen, one frame late at worst; a line
  made of points (LineRenderer) needs many points to look round and can't mix two colours sharply.

## Optimisation

Not measured in a build yet. By design: no garbage while boosting, the scrap is one draw call, and it is off when there is none.

## Progress

- 2026-12-23: requirements and ideas logged. Nothing built yet.
- 2026-12-23: plough and credit chosen, gauge redrawn thinner, refill numbers worked out.
- 2026-12-23: built. Old and new version filmed by a script in copies of the project. Not played by hand yet. EditMode 313/315
  (the two known failures), PlayMode 78/78. In the scripted flight 39 enemies were rammed in 10 boosts and no ship was lost.
- 2026-12-24: decision 6 built: shock cone, bigger flame, no blast. EditMode 312/314 (the two known failures), PlayMode 78/78.
  Not played by hand yet, not measured in a build.
- 2026-12-24: decision 7 built: small round cone, no white square. EditMode 312/314 (the two known failures), PlayMode 78/78.
  Not played by hand yet, not measured in a build.
- 2026-12-24: decision 8 built: burning gas, vapour, wing streaks, smooth cone. EditMode 319/321 (the two known failures),
  PlayMode 78/78. Not played by hand yet, not measured in a build.

## Shots

| Shot | Shows | File | Done |
|---|---|---|---|
| Before | The old boost, flown by a script: the first one goes through enemies only because the ship had just respawned (still protected), the next enemy costs a ship | `media/01-before.mp4` | yes |
| After | The new boost, flown by a script: ramming, scrap, blast; from 9 s the gauge was emptied on purpose to show credit | `media/04-after-scripted.mp4` | yes |
| Shock cone | The boost of decision 6, flown by a script; long boosts at about 3.5 s and 18 s | `media/06-shock-cone-scripted.mp4` | yes |
| Cone before | The big cone and the white square, marked by the owner | `media/07-big-cone-in-play.png` | yes |
| Small cone | The boost of decision 7, flown by a script; a long boost from about 3 s to 5.5 s | `media/08-small-cone-scripted.mp4` | yes |
| Flame before | The solid flame, marked by the owner | `media/09-solid-flame-in-play.png` | yes |
| New flame, close | The boost of decision 8, flown by a script, the picture follows the ship; long boosts at 3 s and 15.5 s | `media/10-realistic-flame-closeup-scripted.mp4` | yes |
| New flame, whole screen | The same flight | `media/11-realistic-flame-scripted.mp4` | yes |
| **In play** | **Owner:** GameDirector: tap, hold until the cone is full, ram a formation, let go, then empty the gauge and press again | `media/05-in-play.mp4` | no |
| Thin gauge | The second mock-up, while boosting on credit | `media/03-thin-gauge-mockup.png` | no |
| Mock-up | The ideas in the chat, while a pile is on the nose | `media/02-mockup.png` | no |
