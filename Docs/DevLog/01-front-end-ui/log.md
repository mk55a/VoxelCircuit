# 01. Front-end UI: curved menu and in-game HUD

Goal: a main menu and an in-game HUD good enough for the first itch.io build.

## Requirements

2026-11-30 · Owner
- A **`MainMenuScene`** with a **Home** screen (Play, which starts Arcade Mode, and Controls) and a **Play** screen
  (Level 1, Level 2 locked, Level 3 locked).
- **The menu is not flat.** It is drawn on a cylinder-like surface, the same way the arena glass is drawn. One panel
  faces the player; the others sit further round the curve.
- **Sliding:** dragging (or scrolling) the mouse sideways turns the surface. The current panel slides away round the
  curve, the next one slides in and **snaps** into place. On Home: Play is one panel, slide to the side and Controls
  comes in. Clicking Play shows Level 1; slide left and Level 2 snaps in.
- **In-game HUD** (to be discussed separately): a **score** counter, a **combo** multiplier that starts at 1x and rises
  (the cap and rules are an unknown, undesigned system), and **lives** shown as "x3".
- **Capture everything:** progress, optimisation, decisions and reasons, with screenshots for every feature,
  including building and uploading the release. This applies to every feature from now on.

## Decisions

### 1. Log every feature, not only the director
2026-11-30 · **Accepted** · Asked by the owner. Format (this `DevLog` folder) proposed by Claude.

### 2. How to draw UI on a curve
2026-11-30 · **Proposed** · Claude. Waiting for the owner.
- **Recommended: UI Toolkit drawn into a RenderTexture (an image the GPU draws into instead of the screen), shown on
  curved glass panels built with the existing `CylinderBand` arc mesh.** Clicks are mapped back: a ray from the mouse
  hits the curved mesh, the hit's texture coordinate becomes a position on the UI. UI Toolkit supports this directly
  (`PanelSettings.targetTexture` plus a screen-to-panel function).
- Why: the menu is real UI (buttons, focus, keyboard and gamepad navigation, text) while the surface is real 3D glass in
  the city, so it matches the arena exactly. The same system later becomes the long-planned "arena glass as an in-game
  canvas" for messages like *Level started*.
- Weighed and not chosen: bending a uGUI world-space canvas mesh (text curves well, but clicks use a flat rectangle and
  need a custom raycaster); a flat UI with a bending shader (looks right, clicks land in the wrong place).
- **Result:**

### 3. In-game HUD style
2026-11-30 · **Open** · To discuss with the owner. Score and combo need a scoring system first (not designed).

### 4. Shape: outside the ring, and more curved
2026-11-30 · **Accepted** · Owner chose between the two shapes in the mock-up ("outside the ring" and "inside the drum").
"Obviously outside the ring", like the arena, with the panels more curved than the first mock-up.

### 5. Keyboard only: no mouse, no dragging
2026-11-30 · **Accepted** · Owner. Each panel does one thing, so the menu needs no pointing:
**Left / Right arrow** turns to the previous / next panel, **Enter** activates the panel in front, **Backspace** goes
back. Dragging is dropped. Gamepad support was considered and left for later.
- Effect on decision 2: the only weakness of bending a uGUI canvas was mouse clicks, and without a mouse that problem
  is gone (Owner's point). See decision 8.

### 6. Key hints in the bottom-right corner
2026-11-30 · **Accepted** · Owner. All navigation keys are shown at the bottom right of the screen.

### 7. Unlock rule: later
2026-11-30 · **Deferred** · Owner: "not an immediate concern". Levels 2 and 3 are shown as locked for now.

### 8. How to draw on the curve, weighed again without a mouse
2026-11-30 · **Proposed** · Claude. Waiting for the owner.
- Without clicks, both ways work. What is left to compare is how well each one curves:
  - **Bent uGUI canvas:** each piece of UI is bent by moving its corners. Letters are small, so they bend well. But a
    long button frame or a divider line is one rectangle with only four corners, so it stays straight unless it is
    cut into many thin pieces first.
  - **UI drawn into an image (RenderTexture) on the curved glass mesh:** everything curves exactly with the glass,
    because the glass mesh is what is curved. No input remapping is needed any more, so this is now the simpler of the
    two. The UI can be uGUI or UI Toolkit.
- Recommendation: keep the image-on-glass approach (decision 2) and drop its input part.
- Owner asked how this works with uGUI: uGUI (with TextMeshPro text) builds the panel layouts; a dedicated camera
  draws them into the image; the glass shader shows the image. See *How it is built* below.
- **Result:**

### 9. Buttons and text curve with the glass
2026-11-30 · **Proposed** · Owner asked whether they should. Claude: yes, everything on a panel is part of the glass,
so it bends with it; flat text in front of curved glass reads as a sticker. The key hints (decision 6) are not on the
glass: they stay flat in the screen corner.

### 10. Only one panel on screen; neighbours go fully off screen · *Superseded by 14*
2026-11-30 · **Accepted** · Owner, after the second mock-up showed the neighbour panels still visible at the sides:
"they are supposed to go completely off screen and come back on to the screen."
- How (Claude): panels are not fixed around the ring. Each panel's angle is *(its index − the current position) ×
  spacing*, and the spacing is the panel's own bend plus enough extra that a neighbour at rest is round the back of
  the ring, out of view. Only the current panel and the one turning in are switched on. Shown in the third mock-up.

### 14. A real ring: all panels on the cylinder, neighbours visible · *Superseded by 15* (the way it was built)
2026-12-17 · **Accepted** · Owner, with a screenshot of another game's menu as a reference for the behaviour: "this game
concept is cylinder ... all panels are on it ... when right button is clicked current panel moves to left, basically
cylinder rotates so it looks like the right side panel comes onto screen." Reverses decision 10.
- How (Claude): no new mode. Neighbours were hidden only because of the big gap (100 degrees) between panels. The
  default is now a tight ring (bend 50, gap 6) and every panel whose near edge faces the camera is drawn; a gap of 100
  gives the old look back. Neighbours are dimmed (Neighbour Brightness 0.4 one step away, dimmer further round).
- The reference only shows how the ring behaves; the look (glass, colours, layout, text) stays VoxelCircuit's own.
- **Result:**

### 15. A fixed ring of slots; screens are placed on it
2026-12-17 · **Accepted** · Owner, after trying decision 14: "lets say there are 5 panels/slots on the cylinder. Not all
of them have to be populated ... show the other slots also in the background behind all, following circumference ...
when play is entered, the slots rotate and stop at level 1 slot, but now with arrows showing that it can now be
rotated." Owner's answers to Claude's four questions: **6 slots** round the full circle; a new screen goes in the
**next slots to the right** (after the current screen's), and Back turns back; the slots behind show **through the
glass as faint frames**; **arrows flat on the screen** beside the front panel.
- How (Claude): `MenuRingState` counts slots without wrapping (so the ring keeps turning the same way) and wraps them
  onto the 6 glass slots; the menu image has one region per glass slot (6 x 1024 px) and each screen's panels are moved
  into the regions of the slots they sit on, so during a turn the old and new screens are both visible; the old one is
  cleared when the turn ends. The glass shader draws both sides: the inside of a slot (seen through the front glass)
  shows only a faint frame (`_BackFrame`), no text. Arrows are two rotated squares in `KeyHints.uxml`.
- Gap, Neighbour Brightness and Turn Rate stay in `MenuRingProfile`; Slot Count is new (the panel's bend follows from
  it: 360 / 6 - gap = 54 degrees). The Panel Bend setting was removed (it is now worked out).
- **Result:**

### 16. A bigger ring
2026-12-17 · **Accepted** · Owner: "Maybe the radius can be made bigger?" Claude: radius 6 → 9 m with the camera 14 m in
front of the panel (was 10.8): the front panel keeps about half the screen height and the ring reads wider. Both are
live settings now: the radius on `Tuning/UI/Menu_Cylinder`, the new Camera Distance on `MenuRingProfile`;
`MenuRing` places the camera (a bigger radius alone, with the camera moved back to match, would look the same).
- **Result:**

### 17. Something in the centre of the ring: a looping voxel simulation
2026-12-18 · **Proposed** · Owner: the slot behind showing through onto the selected panel "disturbs the feel"; the side
slots are fine. Put something in the centre, not created at runtime, in the background of the selected panel, ideally
"a simulation on loop ... of individual voxels, either integrating into each other or disintegrating".
- Claude's plan: an opaque centre that hides the back slots (it writes depth, so their faint frames stop drawing behind
  it), and in front of it one pre-built mesh of a few hundred cubes animated entirely by a shader from time alone
  (assemble, hold, break apart, drift): one draw call, no per-frame script, nothing created at runtime. Mock-up shown
  with three shapes (the Kestrel from its voxel data, a cube core, an orbiting swarm) and two backings (a dark core, or
  cubes only).
- **Owner, after the mock-up:** "not something like this. More alive, the voxel particles are going from bottom of
  screen to the top, in dna strand like flow." And: turning should show "a different angle of the same simulation ...
  almost feeling like we are turning the entire cylinder". *Superseded by 18.*
- **Result:**

### 18. A voxel double helix that turns with the ring
2026-12-18 · **Accepted and built** · From the owner's description in 17; mock-up by Claude; owner: "Yes, build it".
- Cubes stream upward along two strands twisted into a double helix (DNA), with rungs between them and a few stray
  cubes drifting round it, fading in at the bottom and out at the top. A dark column inside hides the back slots.
- It sits on a turntable that rotates exactly with the ring, so each turn also shows the helix from another side (the
  same look as the camera orbiting; the camera itself stays put, so the arrows and key hints don't move).
- Built as one pre-made cube mesh animated by a shader (rise, twist, fade): one draw call, no per-frame script.
- Tuned after the first render (Claude): the column was a 14 m black pillar through the whole screen, so it is now
  6.4 m (just taller than the panels); the bright cubes crossed straight over the panel text, so the glass darkens
  more (glass alpha 0.35 → 0.6) and the helix is dimmer (0.9 → 0.7); the side slots' inside frames are fainter
  (Back Frame 0.6 → 0.25).
- **Result:**

### 19. What the core column should be
2026-12-18 · **Proposed** · Owner: "the core column being black isn't working. it's out of place. what can work with
this style? smoke? light? glow?" Claude showed four animated options: A, a voxel energy core (blocky light cells rising
up the column, brightest in the middle); B, a tower of dim glass cubes with pulses of light climbing through; C, voxel
haze (a blocky purple-blue cloud drifting up, like the sky); D, no column at all (the glass shader stops drawing the
inside of the slots behind the front panel) with only a soft glow behind the helix.
- **Owner chose D:** "D seems simple". **Built (Claude):** the dark column is removed; `MenuRing` tells each slot how
  far round it is and slots past **100 degrees** (Hide Back Beyond, `MenuRingProfile`) stop drawing their inside,
  fading out over 20 degrees as the ring turns (`_BackVisible` on `VoxelCircuit/Menu Glass`), so the side slots keep
  their look; a "Core Glow" quad (`VoxelCircuit/Menu Glow`, added as light, on the ring so it always faces the camera)
  lights the helix from behind. Without the column the whole helix shows, including every rung.
- **Result:**

### 20. A new look for the menu: the tunnel dial
2026-12-26 · **Asked by the owner:** "lets also see more designs for main menu then, obviously similaar to our current one. Thematically cylindrical but aany other tries you got ?"
- **No city in the menu (owner):** "I do not want the city in the main menu. It is in its own scene and just on it's own, maybe a visual/simulation in the back not compulsory."
  Claude's first round had the city in the middle of the ring; all five were redone in an empty dusk scene.
- **Five designs (Claude), on a canvas:** 1, today's glass ring, with loose cubes in the middle that build a ship and drift apart again. 2, no panels: the words stand on the ring, while
  Chasers hunt a ship above them. 3, a big dial at the side with a tunnel of cubes inside. 4, a lock: three stacked rings for mode, level and ship; START lights up when they line up.
  5, the silly one: the ship is there and you shoot the word you want.
- **Down to two (owner):** "The glass ring aand the tunnel daial are nice, lets see full menu screen navigation for both." The words on the ring, the lock and shooting the menu are out.
- **All screens for both (Claude), clickable on the canvas.** Same screens in both: Home (Play, Ships, Controls, Settings, Credits, Exit), levels, ships, keyboard and gamepad, sound / music /
  screen, credits, leave or stay, and the start of a level. Enter goes in, Backspace goes back. The ship is chosen once under Ships and remembered, so Play > Level 1 stays two presses.
  - *Glass ring:* left and right choose; going in raises a new ring from below. The cubes in the middle fall apart and build the ship you are looking at.
  - *Tunnel dial:* up and down choose; going in flies you deeper into the tunnel. Starting a level shoots the ship down it.
- **Favourite: the tunnel dial (owner):** "I love tunnel dial. But adding two player, couch multiplayer will not work i think with tunnel dial, as it shows selected ship."
  - **Proposed (Claude):** one dial with two pointers. When player 2 joins, the dial slides from the side to the middle; player 1 chooses on its left edge, player 2 on its right, each with their
    own colour, and both ships fly in the tunnel. A ready ship turns its nose into the tunnel; when both are ready they dive in. All other screens keep the dial at the side, with both ships in it.
  - *Not decided:* whether the game gets two players at all, player 2's colour (green in the design), and whether both may fly the same ship.
- **Chosen (owner):** the tunnel dial for one player. "love it. no need for player 2 yet. We will do  that later."
- **How it was:** the glass ring of decisions 15 to 19, `media/20-old-menu.mp4`.
- **Result:** built, `media/21-tunnel-dial.mp4`. *What it is like to use: open, the owner hasn't tried it yet.*

### 21. Decided while building the dial
2026-12-26 · Claude decided, the owner can change any of it
- **The tunnel is real 3D, the dial is UI.** Text stays sharp and can be edited in the UI Builder, and the ship in the tunnel is the real model with the cube effect ships already form with.
- **The ship chosen in the menu flies in the level, but only when the level was started from the menu.** Pressing Play in `GameDirector` itself still flies the **Design** on its Ship Look, so
  testing a ship there works as before.
- **The choice is saved per player** (player 1 for now), so a second player needs a second number and no other way of saving.
- **Settings only has Screen** (full screen or a window). Sound and music come when the game has sound.
- **Credits say "made by mk55a"** until the owner chooses a name (`UI/Menu/DialMenu.uxml`, the element `game`).
- **Up and Down now also work wherever Left and Right did** (the same input is used by the game over screen).
- **The old glass ring is deleted.** Asked by the owner on 2026-12-26: "delete the old ring one also." Its scripts, tests, layouts, shaders and assets are gone (37 files). It can still be found in git, and
  `media/20-old-menu.mp4` shows it.

## How it was first built (uGUI) · *Superseded by decision 13*

1. **Panel layouts are uGUI prefabs** (one per panel: Play, Controls, Level 1, ...), with TextMeshPro text, on a UI
   layer only the capture camera sees.
2. **A capture camera** (no scene, transparent background) draws the panel layouts side by side into **one
   RenderTexture asset**. It is switched off and draws only when the menu changes (a new screen, a locked state), so
   a still menu costs nothing to redraw.
3. **Each glass panel is a `CylinderBand` arc** with a menu-glass material: transparent glass, frame lines, and the UI
   image on it. A MaterialPropertyBlock (per-object values without extra materials) tells each arc which slice of the
   image is its own.
4. **`MenuRing`** places the panels by the rule in decision 10 and eases the position toward the chosen panel with the
   frame-rate-independent approach. The angle maths goes in Core (`MenuRingMath`) with EditMode tests.
5. **Input** (Input System): Left / Right arrow, Enter, Backspace. No EventSystem pointer input is needed.
6. **Menu data in ScriptableObjects:** a screen lists its panels; a panel has one action (open a screen, load a level,
   locked). Tuning (radius, bend, spacing, turn speed) in a `MenuRingProfile`.

### 11. Build details decided while building · *partly superseded by 13* (the uGUI parts)
2026-11-30 · **Made by Claude** while building. Decisions 8 and 9 were taken as accepted when the owner replied "I would
love to understand the exact building of this ui ... please explain steps as you do it" (not an explicit yes to each).
- **The UI is added to the glass as light**, not alpha-blended. The capture camera's image then needs no alpha
  channel (URP can drop alpha on the way into a texture), and dark parts of the UI simply add nothing. Fills are kept
  faint (alpha 0.05), because the project renders in linear colour space where blends look stronger than they read.
- **One image for all panels:** 4 slots of 1024 x 640 side by side (4096 x 640). Each glass panel shows its slot via a
  MaterialPropertyBlock. A panel's height comes from the slot's shape, so the UI is never stretched.
- **The layouts live in the built-in UI layer.** The menu camera is blind to it; only the capture camera sees it.
- **Every screen's layout exists in the scene from the start** (Home and Play under the Menu Canvas). Opening a screen
  switches which one is active: nothing is created at runtime (project rule 2).
- **Frames are a small custom uGUI Graphic** (`FrameGraphic`: four thin quads) instead of sprite art.
- **TextMeshPro** for all text (sharp at any size). Its Essential Resources were imported into `Assets/TextMesh Pro`.
- The ring radius is 6 m (the arena's is 60), with the camera 10.8 m in front of the panel at a 40 degree field of view:
  the panel fills about half the screen height, and the camera only sees about 69 degrees round the ring.
- **Result:**

### 12. uGUI now, UI Toolkit later?
2026-11-30 · **Superseded by 13** · Owner: "keep it like this for now", and would rather use UI Toolkit as the newer way.
- Claude: the curve comes from the glass mesh, not the UI system, so UI Toolkit would look the same. A switch would
  only replace the flat layouts (prefabs become UXML/USS files) and the capture (a `PanelSettings` asset with a Target
  Texture replaces the capture camera and canvas). The ring, its maths, the glass shader, input and actions stay.
- Suggested: build the in-game HUD in UI Toolkit first, then move the menu across if it works well.
- **Result:**

### 13. Switch to UI Toolkit now
2026-11-30 · **Accepted** · Owner: "lets switch to UIToolKit as thats what i never used before and would love to learn".
The uGUI version was removed without a recording (owner: "i do not need ugui progress. it was a mistake").
- Kept: the ring and its maths, the glass shader, input, panel actions, the image-on-glass idea, the tests' scenarios.
- Changed (Claude): layouts are hand-written **UXML** (structure) + **USS** (style) files in `Assets/UI/Menu`, editable
  in the UI Builder; a **PanelSettings** asset with a Target Texture draws them into the menu image, so the capture
  camera and canvas are gone; frames are plain USS borders, so `FrameGraphic` is gone; the locked look is a USS class
  (`locked`); TextMeshPro is no longer used (UI Toolkit has its own text). `MenuScreen` / `MenuPanel` became the
  *logic half* of a UXML element: they name their element and switch its display or classes.
- **Result:**

## How it works (technical)

### The tunnel dial (since 2026-12-26)

- **The camera's view is shifted, not turned.** The dial's middle is at the right of the screen, and the tunnel's middle has to be exactly there. Turning the camera to the side would do that too,
  but then the rings are seen at an angle and become egg-shaped. An off-centre projection (the rule for how 3D is flattened onto the screen) keeps them round. `DialProjection` works it out from the
  circle's real place in the UI, so tunnel and dial also fit on wide and on narrow screens; tests check three shapes.
- **The tunnel is one mesh that never changes.** It has 18 rings of 48 cubes, each only knowing its place in the ring and its ring's number. The shader (a small program on the graphics card) places
  them from one number, how many rings have been flown. When a ring passes, every ring takes over the number of the one before it, so the tunnel is endless. One draw call, no script per cube.
- **Which cubes are missing or pink is not stored either:** it is worked out from the ring's number with a hash (a sum that gives a random-looking but always equal answer).
- **The distance starts again at 1024 rings,** together with the pattern. A decimal number that keeps growing gets less exact, and after some hours the tunnel would start to stutter.
- **Deciding and drawing are apart.** `DialMenu` knows the screen, the word and what Enter does. `DialMenuView` (words), `MenuTunnel` and `MenuShip` only look at it. What a word does is a small
  component (`IDialAction`), so a new kind of word is a new class and nothing else changes.
- **How the ship gets into the level:** the menu registers `IShipChoice` as a service (something other code can ask for). It stays when the menu's scene closes, and `ShipLook` asks for it before the
  ship wakes up. No service means the level wasn't started from the menu.
- **Loading is hidden behind the dive.** The level loads in the background from the moment you press Enter, and may start once the dive is over and the loading is done.
- **Changing ships is one number that goes down and up again:** the old ship falls apart, then the new one forms. Pressing quickly just turns it round where it is, so nothing waits in a queue.
- **What went wrong:** the long streaks of the dive first stuck out over the dial's rim, because a cube grew to both sides of its ring. Now it only grows into the depth. And the first film showed
  the menu too slowly: menus run on real time (they must also work while the game is paused), and the filming script took longer per frame than the film showed. It now waits for the real time.

### The glass ring (until 2026-12-26)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

- **The UI is drawn into an image, and the image is shown on curved glass.** UI Toolkit draws the flat menu into one
  RenderTexture (an image the graphics card draws into instead of the screen). The glass is an ordinary curved mesh, so
  text and frames bend exactly with it. Bending the UI itself was the other option, but a long line has only two ends to
  move, so it would stay straight. Code: `MenuCapture`, `MenuPanelSurface`.
- **One image, one material, six panels.** The image (6144 x 640) has one region per glass slot. Each panel is told which
  region is its own through a MaterialPropertyBlock (values for one object, without making a copy of the material).
- **The ring's state is plain maths** (`MenuRingState`, in Core). Slots are counted without wrapping (…5, 6, 7), so the
  ring keeps turning the same way; only when a slot is placed is the number wrapped onto the six real ones.
- **The turn is smooth and the same at any frame rate:** each frame closes `1 - exp(-rate x time)` of the remaining gap.
  A fixed share per frame would turn faster on a faster computer.
- **The helix is animated by the graphics card.** Its mesh is made once in the editor, and each cube stores only which
  strand it belongs to and its place in the stream. The vertex shader (the small program that places every corner of a
  mesh) works out the rest from the time. 196 cubes, one draw call (one order to the graphics card), no script per frame.
- **Work only when something changes:** a panel's shader values and the arrows are touched only when they differ from the
  last frame. All six slots are drawn all the time since decision 15, so the glass overlapping itself is the cost to
  measure.
- **What went wrong, and the lesson:** the keys "didn't work" although every test passed, because the tests set the
  menu's input directly and skipped the keyboard. The cause was that the Game view had no focus. A test that presses keys
  on a virtual keyboard now covers the whole way from key to menu.

## Optimisation

Budget: the menu must hold 120 FPS like the game. Cost to watch: one RenderTexture per surface, transparent glass
overdraw, the city backdrop. Measured in a build: *not yet*.

Built in from the start:
- (uGUI version, superseded) the capture camera drew only for 2 frames after a change.
- UI Toolkit version: no camera. The PanelSettings draws the document into the image itself; whether it redraws a
  still menu every frame is **to be checked in the Profiler** (UI Toolkit keeps its meshes between frames, so the
  cost should be small either way).
- The tunnel dial: one draw call for the tunnel (about 20,000 corners), one for the background, three at most for the ship. **Frame time not measured.**
- (Ring) Only the panel in front and the one turning in are drawn (`IsInView`); the others' renderers are off.
- The image has mipmaps (smaller copies) so the parts of the panel that lean away do not shimmer.
- No per-frame allocations: the input flags, the ring state and the history stack are made once.
- To measure: Development Build, Profiler, frame time with the menu still and while turning.

## Progress

- 2026-11-30: requirements logged; no UI exists in the project yet (no Canvas, no UI Toolkit files). Packages already
  present: uGUI 2.0 (includes TextMeshPro), UI Toolkit module, Input System 1.20.
- 2026-11-30: three mock-ups (two shapes; keyboard-only and more curved; neighbours fully off screen). The owner chose
  outside the ring, keyboard only, and asked to learn uGUI step by step.
- 2026-11-30: **first build of the curved menu.**
  - Core: `MenuRingState` (which panel, how far turned, angles, the horizon maths), `IMenuInput`. 11 EditMode tests.
  - Runtime: `MenuRing`, `MenuCapture`, `MenuPanelSurface`, `MenuScreen`, `MenuPanel`, `OpenScreenAction`,
    `LoadSceneAction`, `InputSystemMenuInput`, `MenuKeyHints`, `MenuRingProfile`, `FrameGraphic`;
    `CylinderBand.SetWall` and `Radius` added. 5 PlayMode tests.
  - Shader `VoxelCircuit/Menu Glass`. Editor tool *Cylinder Shooter > UI > Create Or Reset Main Menu Scene* builds
    the scene, the three panel prefabs, the RenderTexture, the material and the tuning assets, and puts
    MainMenuScene first in the build's scene list (GameDirector second).
  - Problems hit and fixed: (1) TextMeshPro's resources import in the background, so a batch run quit before it
    finished; fixed with Unity's `-importPackage` option. (2) Opening a new scene unloaded the tuning assets the tool
    had just loaded, so the scene saved empty references; fixed by creating the scene first. (3) `CylinderBand` logged
    "requires a cylinder config" because it checks the moment it is added; panels are now built switched off and
    switched on once filled in. (4) The button frames did not draw: `FrameGraphic` had no `CanvasRenderer` (the
    component that hands a uGUI mesh to the canvas); fixed with `[RequireComponent]`. (5) The button fill was far too
    bright (linear colour space); alpha lowered to 0.05. (6) Controls text ran off the panel and LOCKED overflowed its
    frame; text sizes reduced.
  - Tests: EditMode 218/220 (the two known failures), PlayMode 39/39.
  - Renders (made headless by a throwaway script, from the menu camera; the key hints overlay is not in them):
    (renders replaced by the UI Toolkit ones below). **Not yet played by hand.**
- 2026-12-17: **the slot ring** (decisions 14, 15). First a tight ring of panels (14), then, after the owner tried it,
  a fixed ring of 6 glass slots with screens placed on it (15). MainMenuScene rebuilt by the menu tool (6 Panel Slots,
  a 6144 x 640 menu image). Tests: EditMode 250/252 (the two known failures), PlayMode 49/49. Renders `media/11-*`.
  **Not yet played by hand.**
- 2026-12-17: **owner: "enter and left/right keys not working".** Investigation: a new PlayMode test,
  `MainMenuKeyboardTests`, loads the real MainMenuScene and presses keys on a virtual keyboard through the Input
  System (the earlier tests set the menu input's flags directly, so they could not catch a key problem). In a headless
  test run even the virtual keyboard registered nothing, because the Input System ignores devices when the window has
  no focus; with the test telling it to accept input without focus, the right arrow turned the real menu and Enter /
  Backspace worked. So the menu code is fine: in the editor the **Game view needs focus** for keys to reach the game
  (by default arrow keys otherwise go to whichever editor panel has focus). **Owner, 2026-12-18: "now the menu works
  as intended."**
  Also: bigger ring (decision 16), scene rebuilt. Tests: EditMode 250/252 (two known failures), PlayMode 51/51.
  Renders `media/13-*`.
- 2026-12-18: **the voxel helix** (decision 18). Core `HelixLayout` (cube data: strands, rungs, strays) with tests;
  shader `VoxelCircuit/Menu Helix` (rises, twists, shrinks in and out at the ends, strays break off and rejoin, two
  flat light bands); `MenuHelixProfile` (cube counts, column size); editor tool *Cylinder Shooter > UI > Build Menu
  Helix* (builds the mesh asset `Art/Menu/Menu_Helix`, a dark "Core Column", and a "Menu Turntable" under the Menu Ring;
  the main menu builder calls it too); `MenuRing` turns the turntable with the ring. Added to MainMenuScene without a
  full rebuild. 196 cubes, one draw call. Problems hit: (1) the cube corners first wound counter-clockwise, which would
  have shown every cube inside out; caught before running and flipped. (2) A Unity batch run hung for 10 minutes
  because a leftover compiler process from the editor was still holding the project; the stuck run was stopped and
  retried. Tests: EditMode 253/255 (two known failures), PlayMode 51/51 (the ring test now also checks the turntable).
  Renders `media/15-*`. **Not yet seen by the owner in Unity.**
- 2026-12-18: **option D** (decision 19): column removed, back slots hidden by angle, a glow behind the helix. Added to
  MainMenuScene by *Build Menu Helix* (it removes the old column). Tests: EditMode 253/255 (two known failures),
  PlayMode 51/51 (the ring test checks which slots hide their inside). Renders `media/17-*`. **Not yet seen by the
  owner in Unity.**
- 2026-11-30: **switched to UI Toolkit** (decision 13).
  - New: `Assets/UI/UnityDefaultRuntimeTheme.tss` (the theme every UI Toolkit panel needs: default font and looks),
    `Assets/UI/Screen_Panel` (PanelSettings for UI drawn on the screen, 1920 x 1080 design, scales to any size),
    `Assets/UI/Menu/`: `MainMenu.uxml` (both screens; each panel is a template instance in a slot), `PlayPanel`,
    `ControlsPanel`, `LevelPanel.uxml` (templates), `MainMenu.uss`, `KeyHints.uxml`/`.uss`, `Menu_Capture_Panel`
    (PanelSettings drawing into `Menu_Capture`, now in this folder).
  - Removed: the uGUI panel prefabs, `FrameGraphic`, the TextMeshPro resources, the capture camera and canvas.
  - Problem hit: a PlayMode test gave the UI Document an empty layout made in code; the editor's live-reload watcher
    threw an exception on it. Fixed by giving the test document no layout (the tree is built in the test).
  - Tests: EditMode 222/224 (the two known failures; 4 new UXML tests check every element name the scene uses),
    PlayMode 39/39 (5 menu tests rewritten for UI Toolkit).
  - Renders from a real run of MainMenuScene with keys pressed (a throwaway PlayMode test, deleted after):
    `media/03a`-`03e`. **Not yet played by hand.**

- 2026-12-26: **the tunnel dial is built** (decisions 20 and 21). MainMenuScene rebuilt by *Cylinder Shooter > UI > Create Or Reset Main Menu Scene*. Seven screens: Home, Play, Ships, Controls,
  Settings, Credits, Exit. Filmed by script with real key presses, from Home to flying the chosen Beetle in Level 1. Tests: EditMode 445/446 (the known city test), PlayMode 99/100. The one failure,
  `VisualSpin_RotatesOnlyModelAndResetsWhenReused`, is in the Chaser tests and not caused by the menu: it also failed on the project without the menu, and passed with it when run again (Chasers get a
  random pilot, and sometimes that pilot steers a little). **Not played by hand, not measured in a build.**

- 2026-12-26: **the glass ring is deleted.** First checked that nothing else refers to any of its files, by name or by Unity's file ids, and tried it in copies. Tests after it: EditMode 429/430 (the known
  city test), PlayMode 95/95. The totals are lower only because the ring's own 21 tests went with it; the Chaser test that fails now and then passed this time.

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | **Before:** pressing Play in `GameDirector` drops straight into the game: no menu, no HUD (a still plus 5 s of play) | `media/01-before-no-menu.png` | |
| 2 | The mock-up options for the curved menu (screenshot of the chat widget) | `media/02-mockups.png` | |
| 2b | The keyboard mock-up and the "off screen" mock-up | `media/02b-mockup-keyboard.png`, `02c-mockup-offscreen.png` | |
| 3 | First curved panel in the scene, Scene view and Game view side by side | `media/03-first-panel.png` | |
| 3a-e | Renders of the UI Toolkit menu (made by Claude, headless; key hints not in them) | `media/03a`-`03e` | Done |
| 3f | The Hierarchy of MainMenuScene expanded (Menu Ring, Menu UI > screens > panels, Key Hints) | `media/03f-hierarchy.png` | |
| 3g | `UI/Menu/MainMenu.uxml` open in the UI Builder | `media/03g-ui-builder.png` | |
| 9 | **Before:** the menu with neighbours hidden (set the profile's Gap to 100 to get it back), sliding Home to Controls (recording) | `media/09-before-hidden-neighbours.mp4` | |
| 10 | The ring with neighbours visible, turning (recording) | `media/10-ring-visible.mp4` | |
| 11 | Renders of the 6-slot ring: Home, turning, Controls, turning to Play, Level 1, Level 2 (made by Claude) | `media/11-*` | Done |
| 14 | Screenshots of the two centrepiece mock-ups (cube shapes; the DNA helix) | `media/14-core-mockups.png` | |
| 15 | Renders of the voxel helix: Home, turning, Controls (made by Claude) | `media/15-*` | Done |
| 17 | Renders with option D: Home, turning, Controls (made by Claude) | `media/17-*` | Done |
| 18 | The four column options mock-up (screenshot) | `media/18-column-options.png` | |
| 16 | The helix in play: cubes rising, turning the ring, Enter to the levels (recording) | `media/16-helix.mp4` | |
| 12 | The ring in play: arrows appearing and disappearing, Enter on Play turning to the levels, Backspace turning back (recording) | `media/12-slot-ring.mp4` | |
| 3h | `UI/Menu/Menu_Capture` selected, its preview in the Inspector | `media/03h-menu-image.png` | |
| 4 | Sliding and snapping Home → Controls (recording) | `media/04-slide-snap.mp4` | |
| 5 | Play → Level select, Level 2 and 3 locked (recording) | `media/05-level-select.mp4` | |
| 20 | **Before:** the glass ring: turning, Play, the levels, back (made by Claude) | `media/20-old-menu.mp4` | Done |
| 21 | The tunnel dial: choosing the Beetle, Controls, starting Level 1 (made by Claude) | `media/21-tunnel-dial.mp4` | Done |
| 22 | The dial played by hand, with quick presses up and down in Ships (recording) | `media/22-dial-in-play.mp4` | |
| 6 | Profiler in a build with the menu open (frame time) | `media/06-menu-profiler.png` | |
| 7 | HUD in game: score, combo, lives | `media/07-hud.png` | |
