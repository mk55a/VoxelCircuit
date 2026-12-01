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

### 10. Only one panel on screen; neighbours go fully off screen
2026-11-30 · **Accepted** · Owner, after the second mock-up showed the neighbour panels still visible at the sides:
"they are supposed to go completely off screen and come back on to the screen."
- How (Claude): panels are not fixed around the ring. Each panel's angle is *(its index − the current position) ×
  spacing*, and the spacing is the panel's own bend plus enough extra that a neighbour at rest is round the back of
  the ring, out of view. Only the current panel and the one turning in are switched on. Shown in the third mock-up.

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

## Optimisation

Budget: the menu must hold 120 FPS like the game. Cost to watch: one RenderTexture per surface, transparent glass
overdraw, the city backdrop. Measured in a build: *not yet*.

Built in from the start:
- (uGUI version, superseded) the capture camera drew only for 2 frames after a change.
- UI Toolkit version: no camera. The PanelSettings draws the document into the image itself; whether it redraws a
  still menu every frame is **to be checked in the Profiler** (UI Toolkit keeps its meshes between frames, so the
  cost should be small either way).
- Only the panel in front and the one turning in are drawn (`IsInView`); the others' renderers are off.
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
| 3h | `UI/Menu/Menu_Capture` selected, its preview in the Inspector | `media/03h-menu-image.png` | |
| 4 | Sliding and snapping Home → Controls (recording) | `media/04-slide-snap.mp4` | |
| 5 | Play → Level select, Level 2 and 3 locked (recording) | `media/05-level-select.mp4` | |
| 6 | Profiler in a build with the menu open (frame time) | `media/06-menu-profiler.png` | |
| 7 | HUD in game: score, combo, lives | `media/07-hud.png` | |
