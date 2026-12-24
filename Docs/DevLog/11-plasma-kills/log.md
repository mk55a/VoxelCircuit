# 11. Kill explosions (plasma and fire)

Goal: a kill feels rewarding, without pulling the eye away from the enemies that are still alive.

## Requirements

2026-12-24 · Owner: "lets also work on the blue plasma like explosion when those bullets hit enemy, right now its aa white circle.
the explosion is rewarding satisfying, but also doesn't take the players attention to it. plasma particle explosion."

2026-12-24 · Owner, after decision 1: "okay put this effect on enemies when player dashes into them while boosting. for acutal bullet
kills it's not satisfying. Make the enemy ships explode, not like the player ofcourse not same color also. Just a hyper reactive feel
to it. ... we don't need the old white hit effect in circle at all."

## Decisions

### 1. Gas and drops of plasma in place of the white ring
2026-12-24 · **Kept for ramming only** (decision 2) · Owner asked for a blue plasma particle explosion; Claude chose the mix
- **How it was:** a round flash, a ring growing to 1.5 times the enemy, and 10 thin sparks (`media/01-old-white-ring-scripted.mp4`).
- **What was noticed:** "right now its aa white circle."
- **Cause:** the pulse was tinted light cyan, but light that is added up and very bright turns white. And the ring grew over the
  *next* enemy in a formation: a hard, bright outline is what the eye goes to first.
- **Now:** a small cloud of gas that swells, tears and cools from light cyan to deep blue, with 36 drops shooting out of it. The air
  brakes them, they turn from streaks into dots, drift and burn out. All of it is blown along the shot. Gone in 0.5 s.
- **How it stays out of the way:** no outline and no big shape; bright only for the first few frames, then dark blue; it stays about
  where the enemy's own cubes fly; the drops dim early.
- **Three mixes were filmed** (`media/04-three-mixes.png`, top to bottom): drops and a little gas (chosen), nearly only drops (a
  firework, too busy) and mostly gas (a big ball that covers what is behind it). After choosing, the drops were made bluer and
  40% dimmer, because all of them starting at one point made a white star.
- **Where it plays:** every enemy *killed* by the player's bullets, shockwave or ramming, and also those that crash into the ship.
  A hit that doesn't kill keeps the hit flash on the enemy and the bullet's own vapour. The death explosion still clears enemies
  without a pulse.
- **Not changed:** the Bomber's orange blast ring, because it shows the zone that hurts, and the rings of the pickups.
- **Result:** the owner: "this is fine" for ramming, but for bullet kills "it's not satisfying". Before and after: `media/05-before-after.png`; film
  `media/02-plasma-kills-scripted.mp4`, and four times slower and closer `media/03-plasma-kills-closeup-slow-scripted.mp4`.

### 2. Shot enemies explode, rammed ones burst into plasma
2026-12-24 · **Built** · Owner decided the split, the explosion and that the ring goes; Claude chose the colour and the timing
- **How it was:** every kill was the quiet blue plasma of decision 1 (`media/02-plasma-kills-scripted.mp4`).
- **What was noticed:** "for acutal bullet kills it's not satisfying."
- **Cause:** decision 1 was made not to be noticed. That works when you fly through an enemy yourself, but a shot that lands far away
  needs an answer you can see.
- **Now, shot (bullets, shockwave):** a line of light along the shot for 0.07 s, a fireball that is nearly full size after about 5
  frames, three smaller pops running through the ship behind it, 26 burning fragments that slow down and fall, and the ship's own
  cubes thrown apart 2.2 times faster (`Shot Force` on `Debris_Chaser`). Gone in 0.5 s.
- **What makes it "hyper reactive":** the first frame is the brightest, nothing builds up first, and the pops make one hit feel
  like a chain reaction.
- **Now, rammed while boosting:** the blue plasma. Also for enemies that burst on the shield, because that is flying into them too.
- **Colour:** three were filmed (`media/10-explosion-colours.png`, top to bottom: hot pink, red-orange, pink with orange). Red-orange looks
  most like ordinary fire, but is close to the player's yellow death blast. Hot pink is the enemies' colour, so three explosions
  now say three things: **pink = I shot it, blue = I rammed it, yellow = I died.**
- **Making it calmer again where it matters:** the first version hid the next enemy of the formation, which is pink too. It was made 20%
  smaller and lets more of what is behind it through; live enemies also have their outline.
- **No white ring in combat:** the Bomber's blast had one too. It is a bigger pink explosion now, about as big as the zone that
  hurts. Only the pickups still use the ring.
- **Result:** *(open: not played by hand yet)*. `media/07-enemy-explosions-scripted.mp4`, close up and slow
  `media/08-enemy-explosions-closeup-slow-scripted.mp4`, and shot, ram and mine one after another
  `media/09-shot-ram-mine-slow-scripted.mp4` (set off by the script, without enemies).

## How it works (technical)

- **All bursts on screen are one draw call** (one order from the processor to the graphics card). This is GPU instancing: the same
  small mesh (41 squares: 1 for the gas, 40 for drops) drawn many times, each time with its own place, age and size.
- **No particle is stored or moved by the processor.** The shader (the program on the graphics card) works out where each drop is from
  the burst's age. Things braked by air follow a fixed curve (fast at first, then ever slower), so there is nothing to add up.
- **Drops stretch with their speed.** Fast = a streak, slow = a dot. That is what a camera does, and it makes the braking visible.
- **There is a ceiling.** `LiveBursts` (Core, tested) is a list of fixed size, 48. One kill more replaces the oldest burst, which has
  almost faded. A shockwave that kills a hundred enemies can't make it cost more, and nothing is allocated per kill.
- **No scene set-up.** The existing `PulseEmitter` draws the bursts; a `PulseProfile` can now name a plasma burst. All enemies share
  one profile, `Pulse_Vaporize`, so changing that one asset changed every enemy, and new enemies get it too.
- **The cause of death chooses the effect.** Every destroyed enemy already reports why it died (shot, rammed, crashed). `PulseProfile.For`
  picks the profile from it, in one asset, so no enemy prefab was touched. (Decision 2)
- **Fire is the plasma's system with another shader.** The code only knows "material, mesh, age, size", so it was renamed from Plasma
  Burst to Burst and the explosion needed no new drawing code. The shader decides what each square is: fireball, pop, flash,
  fragment. (Decision 2)
- **Fire needs dark parts.** The first pink version was evenly bright and looked like cotton candy. Dark cracks between the billows
  and faster cooling made it read as fire. (Decision 2)
- **Tone mapping changes colours** (it squeezes very bright light into what a screen can show): bright orange came out yellow, the
  player's colour. The flame colour had to be much redder than it should look. (Decision 2)
- *Other options:* more Unity particle systems (the processor moves every particle, and each scene needs them set up), or
  changing the colour of the old ring (it would still be a ring).
- **What went wrong:** (1) The first drops all had one thickness and looked like flower petals. Many fine ones and a few big ones look
  like liquid. (2) The first cost measurement compared two frames, and the frame with *more* on it came out cheaper: the computer
  was still speeding up. Now the bursts are switched on and off within the same frame.

## Optimisation

Measured by script in the editor (RTX 4070 laptop, 1280 x 720): 48 bursts at once, the most there can be. 2.26 ms per frame with them,
2.51 ms without, so their cost is smaller than the error of the measurement (about 0.3 ms). Measured in a build: *not yet*.

Decision 2: 48 explosions at once, all in their first frames: 1.92 ms per frame with them, 1.84 ms without. Another run, with the test
suites running at the same time, gave 0.75 ms. In a build: *not yet*.

## Progress

- 2026-12-24: built. New: `LiveBursts` (Core), `PlasmaBurstProfile`, `PlasmaBurstBatch` (Runtime), `PlasmaBurstSetup` (Editor),
  `Art/Shaders/PlasmaBurst.shader`, `Art/VFX/Plasma_Burst`, `Materials/VFX/Plasma_Burst`, `Tuning/Effects/Plasma_Kill`. Changed:
  `IPulseEmitter.Emit` takes a push direction, `Pulse_Vaporize` has the plasma and no flash, ring or sparks (*Cylinder Shooter >
  Enemies > Set Up Plasma Kill Explosion*, already run). EditMode 350/352 (the two known failures), PlayMode 82/82.
- 2026-12-24: decision 2. New: `Art/Shaders/EnemyExplosion.shader`, `Materials/VFX/Enemy_Explosion`, `Tuning/Effects/Explosion_Kill`,
  `Explosion_Blast`, `Pulse_Ram`; `Shot Force` on debris profiles (1 = as before; the player's ship is unchanged). Renamed:
  `PlasmaBurstProfile`/`Batch` to `BurstProfile`/`BurstBatch`, `Plasma_Kill` to `Plasma_Ram`, `Plasma_Burst` mesh to `Burst_Squares`,
  the menu to *Cylinder Shooter > Enemies > Set Up Kill Explosions* (already run). EditMode 353/355 (the two known failures),
  PlayMode 82/82.

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | The old white ring (scripted, made by Claude) | `media/01-old-white-ring-scripted.mp4` | Done |
| 2 | The plasma kills (scripted, made by Claude) | `media/02-plasma-kills-scripted.mp4` | Done |
| 3 | The same close up, four times slower (scripted, made by Claude) | `media/03-plasma-kills-closeup-slow-scripted.mp4` | Done |
| 4 | Three mixes, and before and after (made by Claude) | `media/04-three-mixes.png`, `media/05-before-after.png` | Done |
| 5 | **Owner:** GameDirector: shoot down a whole formation, boost through another one, then clear a crowd with the shockwave (K) | `media/06-in-play.mp4` | |
| 6 | The enemy explosions, normal and close up (scripted, made by Claude) | `media/07-...mp4`, `media/08-...mp4` | Done |
| 7 | Shot, ram and mine compared, and the three colours (made by Claude) | `media/09-...mp4`, `media/10-explosion-colours.png` | Done |
