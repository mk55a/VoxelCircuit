# 17. The top of the screen and the game over screen

Goal: the numbers during the run feel alive, and a run ends with a clean, sleek screen instead of a box.

## Requirements

2026-12-26 · Owner
- "now lets do the game over screen once more. even the top ui,, just give me few suggestions to make it more game feel."
- After the first suggestions: "game over screen are bad. No need to make it voxel based. just clean." Game over, the score, the best score, the ship you played with at the side, try
  again or exit to the main menu.
- "I like the heat but don't needd ship ui on the top left for health. Just one health icon something white", with the number of shockwaves next to it. No "+820" next to the score.
- "maybe the camera aangle can change, looking doing at the cylinder? or isometric aangle, it transitions in bbackground as game over screen shows up"
- "Game Over text can be harder not pixels/voxels style. Sleek."
- "i like game over 3 but buttons from game over 2 and the blue color being used in game over 2."

## How it was

- **Top of the screen:** "LIVES x3" as text, the bonus always the same size, small captions under the numbers. When the bonus was lost, the number simply said 1.00x again.
- **Shockwave:** no limit. It could be fired again as soon as the last one was gone.
- **Game over:** a framed glass panel in the middle over a frozen, darkened game. Nothing moved.
- Code and layout: git commit `0990722`. The owner recorded the old version.

## Decisions

### 1. The top of the screen: "Heat"
2026-12-26 · **Owner chose Heat** from designs by Claude, without ship icons and without the "+820"

- The bonus grows with its value (60 to 122 px, full size at 2.00x).
- It also shook while it was red, and a lost bonus tipped over and fell off the screen. *Superseded by decision 6.*
- One white health cross (the shape on the health pickup) with the number of ships. Losing one turns it red for a moment.
- One white `( • )` with the number of shockwaves. It opens when one is used or earned, is dim at 0, and shakes when K is pressed with none left.

### 2. How many shockwaves the player has
2026-12-26 · **Proposed by Claude.** The owner asked for the number on screen, not for a rule; told about this one, the owner said "build it"

- Start with 2, earn one every 50 kills, hold 3 at most. All three are on `Tuning/Player/ShockwaveSupply`.
- Shots, the shockwave and ramming count as kills. Crashes, and enemies destroyed by the player's own death explosion, don't.
- While the player is full, kills don't count towards the next one. So saving them up has a price, and a used one never comes back at once.
- Pressing K while a wave is still running costs nothing.
- It replaces the charge meter that was planned (backlog 6). *The numbers have not been played yet.*

### 3. The game over screen: "Along the ring"
2026-12-26 · **Owner chose design 3 with the buttons and the blue of design 2** · three designs by Claude

- The others: 1, the whole city from above at an angle; 2, looking straight down on the ring, with very large narrow letters.
- An earlier round built from cubes, glass and wreckage was rejected ("No need to make it voxel based").
- Order: the camera swings round (1.6 s), GAME OVER slides in, the ship flies in from the right, the score counts up, the best score appears, then the buttons.
- Beating the best score turns the caption into a yellow "New best score".
- Enter during the animation only skips to the end. A second press chooses. So nobody restarts by accident (Claude).

### 4. The game slows down instead of stopping at once
2026-12-26 · Claude, after seeing it on film

- **How it was:** the game stopped the moment the screen opened. The old panel hid that. With the open view, the explosion hung there as a brown cloud and bullets stood still in the air.
- **Now:** it runs on for 1 s and then slows to a stop over 1.7 s, so the fire burns out while the camera moves.

### 5. Fonts
2026-12-26 · Proposed by Claude, download approved by the owner

- Saira Semi Condensed (HUD), Exo 2 (game over) and Barlow Condensed (buttons). Free under the Open Font License, also for games; the licences are next to them in `UI/Fonts`.

### 6. A lost bonus is quiet again
2026-12-26 · **Owner**, after seeing it built

- **How it was:** the red number shook, and when the bonus was lost it fell off the screen.
- **Noticed:** "the bonus become red and falling off is very. Just keep it normal."
- **Cause:** the biggest movement on the screen was at the moment something was lost, near the top centre, while the player is busy flying.
- **Now:** green, then yellow, then blinking red as in dev log 02, and after that simply a small white 1.00x. It still grows with its value. Claude read "normal" this way.
- The code for the shaking and the falling was taken out, not just switched off, so there are no settings left that do nothing.

## How it works (technical)

- **The camera moves round the ring, not through it.** Its position is stored as angle, distance from the middle and height, and those three are blended. Blending two plain positions
  would draw a straight line, which on a ring cuts through the buildings.
- **It takes the camera over without the other camera scripts knowing.** `GameOverCamera` runs last in every frame and overwrites what they did.
- **Everything on the screen uses real time.** The game behind it slows down to zero; an animation on game time would stop with it.
- **The ship is a photo, not a model.** An editor tool photographs each ship once. A second camera filming the model would cost a render every frame. What it costs: after changing a
  ship's model, run *Cylinder Shooter > Player > Take Ship Portraits* again.
- **How the photo gets its see-through background:** the camera doesn't store how see-through a pixel is. So the ship is photographed on black and on white. Where both are the same, there
  is ship; where they differ, there is background.
- **The icons are drawn as shapes** (Unity's `Painter2D`), not pictures, so they are sharp on every screen, and the two halves of the shockwave can move.
- **The stock is optional,** like the score. A scene without one, such as LookTest, has unlimited shockwaves for testing.

## Result
- Seen in the film (made by script): every part comes in as designed and the background is clean. The bonus turns red and goes back to 1.00x without shaking or falling.
- How it feels, and whether 2 / 50 / 3 are the right numbers: *open, not played by hand yet.*
- Frame time: *not measured.*

## Progress
- 2026-12-26: designed on a canvas in two rounds, then built and tested in a copy. EditMode 429 of 430 (the known city test), PlayMode 97 of 97.
- 2026-12-26: shaking and falling bonus removed. EditMode 428 of 429 (the same city test; one test went with the falling number), PlayMode 97 of 97. Final clip filmed again.
- Still to do by the owner: run *Cylinder Shooter > UI > Add HUD To Open Scene* once in GameDirector and save.

## Shots
| Nr | What | File | Status |
|---|---|---|---|
| 01 | **Owner:** the old HUD and game over (already recorded; put the file here) | `media/01-old.mp4` | To add |
| 03 | Final: the bonus grows and is lost, shockwaves, a lost ship, the last death and the game over screen (by script) | `media/03-final.mp4` | Done |
| 04 | **Owner:** in GameDirector: build a bonus, wait until it turns red and is lost, use all shockwaves and press K once more, then lose every ship | `media/04-in-play.mp4` | To do |
