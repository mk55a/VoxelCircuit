# 16. The shockwave, made realistic

Goal: the shockwave fits the other effects: moving gas and light, no blocks.

## Requirements

2026-12-25 · Owner
- "lets now re do the shock wave, fiiting our new style of effect.s"
- After seeing the four looks: "Plasma front is right. but the plasma edge is thicker."
- After playing it: "when you are at top or bottom, the shape changes. I want the pulse explosion react to the border, and that acts as bounds, so it will
  always be forced into the same consistent shape."
- From earlier logs, still valid: effects are realistic and so is their physics; no white ring or flash in combat; the player's effects are cyan and blue;
  120 frames per second.

## How it was, and the cause

- `media/01-old-wave.mp4`. Code and materials: git commit `5f737e0`.
- **Blocky:** the glow is cut into 24 rows that flicker by themselves, with square "vapour" cells. That was the style before dev log 09.
- **Nearly white, and a flash:** brightness goes up to 5 times at the release, and a Volume (screen-wide colour settings) brightens the whole picture on top.
- **Colour fringes:** the same Volumes split the picture into red, green and blue. Every lit window turns into coloured dots, which hides the wave.
- **The pattern rides along with the wave,** because it is measured on the moving strip. Real gas stays where it is when the front has passed.
- **A bug found while filming:** half of the wave disappears as soon as its front leaves the screen, although 8 m of trail should still be seen. Unity skips
  objects outside the picture, and it only knows the size of the flat strip, not the shape the shader bends it into.

## Decisions

### 1. Which look
2026-12-25 · **Owner chose B, the plasma front** (without the blackout) · looks proposed and prototyped by Claude

| | Idea | What you see |
|---|---|---|
| A Pressure wave | Only air. A real blast squeezes water out of the air for a moment | A thin edge that bends the city, and fog behind it that dries up |
| B Plasma front | The same plasma as the bullets and the ramming | A hot edge, torn threads of gas that cool from cyan to deep blue |
| C Storm front | The air is charged | Lightning running through a glowing mist |
| D Blackout | An electric pulse (EMP) | A clean ring; the city's windows go out as it passes and stutter back on |

- In all four: the edge bends what is behind it, the ring is exactly the one that kills, no flash and no colour fringes, and the bug above is gone.
- Claude's pick: **B with the blackout of D**.
- Timing, size and what it kills are not changed.
- Prototype shaders: `ArtSource/Ideas/shockwave_looks/`.

### 2. How thick the edge is
2026-12-25 · Owner: "the plasma edge is thicker" · widths proposed by Claude

- Claude read this as "too thick" and made it thinner. **That was wrong. Owner: "I meant thicker"**, so it is now the "Thicker" column.
- At that width the edge came out nearly white, and the owner wants no white rings. So its colour went from (1.1, 1.7, 2.0) to (0.45, 1.35, 2.0): less red, so it stays
  cyan (Claude). A bluer one was tried too, but it no longer looked hot.
- The width is three things on top of each other: the line, its glow, and the gas right behind it that was still hot. Each has its own slider now,
  in metres, on `Materials/VFX/Shockwave`:

| | First version | Thin (tried) | Hairline | Thicker, in the game now |
|---|---|---|---|---|
| Edge Width | 0.16 | 0.07 | 0.035 | **0.3** |
| Edge Glow Reach | 0.25 | 0.14 | 0.07 | **0.3** |
| Hot Gas Behind The Edge | 2.6 | 1.3 | 0.6 | **4** |

### 3. The screen effects
2026-12-25 · Claude, follows from the owner's "no white flash" rule

- The colour fringes and the brightening of the whole picture are switched off in both Volume profiles (`Tuning/Effects`), the extra bloom in the release one. The vignette and
  the lens bend stay. The old numbers are still there: tick the effect to get it back.
- `Player_Shockwave` > Visual Length went from 8 to 13.6 m, because the gas thins out towards its end and 8 m looked short. Nothing else on it changed.

### 4. The borders push the ring
2026-12-25 · *Superseded by decision 5* · Asked for by the owner · how it moves: Claude · what the owner saw: `media/02-noticed-in-play.png`

- **How it was:** the ring's centre stayed where the ship was. Near the top or bottom it grew until it reached the *other* border, up to 13 m each way instead of 7,
  and everything past the near border was cut off. So you saw a half circle at the borders and a whole one in the middle.
- **Now:** the ring grows round the ship until it touches a border. From then on the border pushes its centre away exactly as fast as the ring grows. It ends up filling the
  arena from border to border, in the same shape and place wherever the ship was. The ship always stays inside.
- **What kills changed with it,** because both use the same shape: fired at the top, the ring reaches the bottom about twice as early as before.
- Where it presses against a border the ragged edge is smoothed out, and the gas ends at the border, so nothing pokes through.

### 5. The ship stays in the centre, then the ring opens into ( )
2026-12-25 · Owner, about decision 4: "no the preview is wrong. Ship is always at the center of the pulse shockwave. Just that the cirular one shapes into ( ) where it
is triggrered from." · how it moves: Claude · `media/03-final-wave.mp4`

- **What was wrong:** the border pushed the small ring away, so near a border the ship sat at the ring's edge.
- **Now:** while the ring forms, the ship is its centre; a border only stops the side that touches it. When the wave is thrown, both halves open into the same ( ) from border to
  border, wherever it was fired. From 14 m on every wave is exactly the same.
- **Also tried:** ( ) that stays widest at the ship's height. At a border that gives a D instead of a ( ), so not the same shape everywhere.
- **What kills follows the shape,** as before.
- The distance at which it is fully open is `Flatten Distance` on `Player_Shockwave` (14 m, not changed).

## How it works (technical)

- **Same shape at the end, different start:** the ring has a middle height and a reach above and below it. All three slide from "round the ship" to "from border to border"
  while the wave travels from 4 to 14 m. That takes about six frames, so it looks like one movement.
- **Hitting enemies while it opens:** the game checks the strip the front crossed since the last frame, so that fast waves skip nobody. While it opens, some heights are
  reached faster than the middle travels, so that strip is worked out from the ring's shape in both frames. A test fires a wave with a very thin kill band at only 5 frames
  per second and checks that nobody on the wall is missed.
- **A spike under the ring:** the first version had one for a few frames. The shader counted points outside the ring as "behind the front" as soon as the two halves
  separated. That mistake was there from the start, but the arena's border had always hidden it.
- **The ring is worked out per pixel, in metres.** Before, the mesh was bent into a ring and the pattern stretched with it. Now the shader (the program that colours
  each pixel) asks "how many metres behind the front am I?". Everything follows from that number: edge, heat, age of the gas, how strongly light bends.
  It is the same half ellipse the game uses to decide what is hit, so you see what kills. The visible line is up to 0.35 m uneven; the kill area is not.
- **The gas is measured from the place where the wave started,** so it hangs in the air and the front runs through it. The two halves use different parts of the pattern,
  so they are not mirror images.
- **Bending the light:** squeezed air at the front bends it one way, thin air right behind it the other way. The old version wobbled evenly along the whole trail.
- **Why half the wave vanished:** Unity skips an object when the box around it is outside the picture. The box fitted the flat strip of 1 m, not the shape the shader
  makes of it. `ShockwaveBounds` works out the real box once, when the level starts. What it costs: the wave is sometimes drawn although only empty air of it is on screen.
- **Cost:** 0.05 to 0.25 ms per frame, 0.8 ms at worst, when the wave fills the screen. Measured in the editor at 1920 x 1080 by drawing the same picture with and without
  the wave. Not included: the copy of the picture that the bending needs (the old wave needed it too). **Not measured in a build.**
- **Something the tests taught us:** a test of the ship's roll failed now and then, although nothing of the ship had changed. It adds up how far the ship turned each frame.
  An empty test scene runs at thousands of frames per second, so one frame turns the ship by about 0.1 degrees, and Unity's `Quaternion.Angle` calls such small angles
  zero. The test now runs at a fixed 60 frames per second.

## Result
- Seen in the films: no blocks, no flash, no fringes, and the gas stays visible after the front has left the screen. The owner played it once and the only remark was about the shape near the
  borders (decisions 4 and 5). How it feels with that change: *open.*

## Progress
- 2026-12-25: old wave filmed; four looks prototyped in a copy and filmed. Nothing in the game has changed yet.
- 2026-12-25: plasma front built with a thinner edge. EditMode 401 of 402 (the known city test), PlayMode 94 of 94.
- 2026-12-25: edge made thicker and cyan. Same test results.
- 2026-12-25: owner played it and asked for the same shape everywhere; the borders now push the ring. EditMode 414 of 415 (the known city test), PlayMode 94 of 94.
- 2026-12-25: owner corrected decision 4; the ship is the centre now and the ring opens into ( ). Same test results.

## Shots
| Nr | What | File | Status |
|---|---|---|---|
| 01 | Old wave, real speed and 3x slower (by script) | `media/01-old-wave.mp4` | Done |
| 02 | The owner's screenshots: round in the middle, cut off at the top | `media/02-noticed-in-play.png` | Done |
| 03 | The final wave, fired at the top, middle and bottom, real speed and 6x slower (by script) | `media/03-final-wave.mp4` | Done |
| 04 | **Owner:** GameDirector: press K in the middle, at the top border and down on the deck | `media/04-in-play.mp4` | To do |
