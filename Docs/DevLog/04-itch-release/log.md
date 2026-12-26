# 04. First itch.io release (build and upload)

Goal: a downloadable Windows build of VoxelCircuit on itch.io.

## Requirements

2026-12-01 · Owner: "I want to make a build and upload on itch io."
- Screenshots of building and uploading for the write-up (dev log rule).

## Checks before the first build (Claude, 2026-12-01)

Found in the project settings:
- **Product name is `ResogunFeatures`**, company `DefaultCompany`. The product name is the window title, the
  `.exe` name and the save-data folder, and it uses another game's name: rename to `VoxelCircuit`.
- **`LookTest` is ticked in the build's scene list**: it would ship for nothing (untick it). MainMenuScene is first and
  GameDirector is in, which is what the menu needs.
- **No frame rate cap**: VSync is off and nothing sets a target frame rate, so the game runs as fast as the GPU allows
  (the menu could run at thousands of FPS, hot and noisy). Backlog 9 wants 120 FPS.
- **No way to quit or leave a level**: the menu has no Quit, and in a level there is no Esc/pause. In fullscreen a
  player can only Alt+F4.
- The sandbox spawner (F/B keys) is compiled out of release builds (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`); its
  component in GameDirector becomes a "missing script" warning in the player log, nothing visible.

## Decisions

### 1. What to fix before the first build
2026-12-01 · **Open** · Claude recommends: rename to VoxelCircuit, cap the frame rate, add Quit to the menu and Esc to
leave a level. Waiting for the owner.

## How it works (technical)

*Added 2026-12-23 by Claude, from the code and the notes in this log.*

*Only the preparation so far; the build's own choices come when it is made. The settings were checked again on 2026-12-23:
the name, the extra scene and the missing frame rate cap are still as described above.*

- **Debug tools are removed at compile time.** The sandbox spawner is inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so
  its code doesn't exist in a release build: it costs nothing there and nobody can switch it on. The price is a harmless
  "missing script" warning for the object that carries it.
- **Why a frame rate cap matters:** without one, a simple menu runs as fast as the graphics card can go, which means heat
  and fan noise for nothing. VSync (waiting for the monitor) or `Application.targetFrameRate` both solve it. VSync also
  prevents tearing, but follows the monitor, so it only gives 120 FPS on a 120 Hz screen.
- **Development build for measuring, release build for players.** The Profiler needs the first one, which is slower and
  contains the debug tools.

## Progress

- 2026-12-01: log started; settings checked (above).

## Shots

| # | What to capture | File | Done |
|---|---|---|---|
| 1 | File > Build Profiles: Windows selected, the Scene List | `media/01-build-profiles.png` | |
| 2 | Player Settings: product name, version, icon, resolution | `media/02-player-settings.png` | |
| 3 | The finished build folder, and the game running from the `.exe` | `media/03-build-folder.png` | |
| 4 | itch.io: the new project form (title, kind = Downloadable, upload with Windows ticked) | `media/04-itch-new-project.png` | |
| 5 | itch.io: the draft page, then the public page | `media/05-itch-page.png` | |
| 6 | Downloading it from itch.io on a clean folder and playing (recording) | `media/06-first-download.mp4` | |
