# VoxelCircuit

Current Gameplay:

https://youtu.be/SdwX2gQ8QgM

[![Current gameplay](https://i.ytimg.com/vi/SdwX2gQ8QgM/maxresdefault.jpg)](https://youtu.be/SdwX2gQ8QgM)

Current progress:

![The current game: the Kestrel fighting waves of Chasers and Bombers sent by the spawn director](Docs/Media/progress-6-gameplay.gif)

A side-view arena shooter on a wrap-around cylinder, made in Unity 6 (URP, C#). Ships and enemies are built from cubes, and they break back into cubes when destroyed.

This is an open, in-progress project. I push each feature as I finish it, so the commit history shows how it grows.

## Dev logs

I write about how the game is made on my site: [Voxel Circuit](https://mk55a.github.io/games/voxel-circuit/).

- [Cylinder maths](https://mk55a.github.io/games/devlog/cylinder-maths): how a world with no edges works.
- [Shader of the bomb](https://mk55a.github.io/games/devlog/shader-of-the-bomb): how the shockwave is drawn.
- [The game director](https://mk55a.github.io/games/devlog/game-director): how the game decides what to send at you.

## Why I'm making this

I was playing Resogun in two-player recently. It was a lot of fun, and always a challenge to beat. There's a skill you build up over repeated plays, and the difficulty shifts as you go: you can't predict how the enemies will move, but you can sense the intensity building, through the music and everything else happening on screen.

So I took making a game like that as a challenge. Not a clone, but a recreation of that core: a mechanic you get better at through practice, with a real sense of reward when you do.

To get there I'll need to build a lot of my own tools for tuning and testing movement, attacks, animation, VFX and the environment. Building everything up from bare bones is the goal.

## Progress

Where it started: a greybox prototype with the ship controller, the wrap-around world, the side-on camera and the first enemies, all as placeholder shapes.

![Greybox prototype: placeholder ship flying around the cylinder arena with the first Chasers](Docs/Media/progress-1-greybox.gif)

Then: the Kestrel player ship, a formation of 25 Chasers moving in a wave, and voxel destruction. Each kill gives a short cyan pulse, and the enemy's own cubes are thrown away from the player and fall to the floor.

![Voxel destruction: the Kestrel shoots through a wave formation of magenta Chasers that break into voxel debris](Docs/Media/progress-2-voxel-destruction.gif)

Then the look and aesthetics: the city, the glass arena, the toon shading and the shockwave.

![Look and aesthetics, update 1](Docs/Media/progress-3-city.gif)

![Look and aesthetics, update 2](Docs/Media/progress-4-look-update-2.gif)

![The shockwave clearing a formation](Docs/Media/progress-5-shockwave.gif)

### How it looks now

The main menu: glass panels on a ring that turns between screens, with a voxel helix flowing up through the middle.

![Main menu: the ring turning from Home to Play and the level panels](Docs/Media/menu-ring.gif)

Score and bonus: every kill raises the bonus, and the bonus colour shows how long you have before it drops back to 1.00x.

![Score and bonus on the HUD](Docs/Media/score-hud.gif)

Player death: the game slows down while a fireball swells, then it bursts, destroys every enemy nearby, and the ship comes back in the same spot. Lose the last life and the game over screen shows your score and your best.

![Player death: the fireball bursting and clearing nearby enemies, the respawn, then the game over screen](Docs/Media/player-death.gif)

Currently working on adding more juice to the game for high octane gameplay.

## What's in it so far

### Movement and feel
- Ship controller running in a fixed timestep: thrust, drag, extra thrust when reversing, a boost with a cooldown and a gradual return to normal speed, and a short turn-around instead of an instant flip.
- The ship banks into turns, the camera leads in the direction of travel, and the field of view widens while boosting.
- Shockwave: the player's special move. A ring that grows from the ship and sweeps around the whole cylinder, clearing everything it passes.
- Ship, weapon, enemy and effect settings are ScriptableObject assets, so tuning happens in the Inspector.

### Enemies
| Enemy | Behaviour |
|---|---|
| Drifter | Slow, flies in a straight line |
| Chaser | Steers toward the player with a limited turn rate, so it can be dodged; turns away from the top and bottom edges |
| Bomber | A floating mine that blows up when you get too close |

Formations: horizontal lines, vertical columns, grids and wave queues. They move as a group and break apart into individual AI once they get close to the player.

A spawn director decides what comes next. It earns credits over time and spends them on groups of enemies, so every run plays differently. Each level is a list of stages, and each stage sets how much pressure there is, how the enemies arrive and from where. Groups arrive just off the edge of the screen, so the enemies come to you.

### Main menu
Built with UI Toolkit. The screens are drawn into a texture, and curved glass panels on a ring show it. Left and right turn the ring, Enter selects, Backspace goes back.

### Architecture
- `Game.Core` holds the gameplay maths and state with no MonoBehaviours, so it can be unit tested directly. `Game.Runtime` holds the Unity components and `Game.Editor` holds tools.
- Every object is stored as an angle and a height on the cylinder. Wrap-around needs no teleporting at the edges, and shortest-angle maths handles steering, spawning and collision across the seam.
- One `GameInstaller` sets up the shared services.
- Anything that can be destroyed implements `IDestructible`. Debris and pulses listen for its event separately, so a new effect or a new destructible doesn't require changes anywhere else.
- Bullets, enemies, debris and pulses are pooled or share particle systems, so a kill doesn't create new GameObjects.

### Voxel models
Ships are made as voxel grids and exported as a merged mesh (with hidden faces removed), palette textures, an editable `.vox` file, and the per-cube data the debris uses.

## Tools

### Generating a city

The city wraps all the way around the arena, so it is seen from every angle. Placing hundreds of buildings by hand would be slow, and every change to the skyline would mean doing it again. So the city is generated.

The buildings come from a small voxel kit made with a Python script: bases, shafts, setbacks and crowns on a 4 m grid, all sharing one material. The City Generator stacks them into buildings and lays them out inside the arena, either along grid streets or in noise clusters. A seed makes a layout repeatable, so I can try many skylines quickly and keep the one I like.

![City Generator in the Inspector](Docs/Media/city-generator.png)

To use it: select the city plane, choose **Cylinder Shooter > City > Add Generator To Selected Plane**, add building prefabs from `Assets/Art/City/Prefabs`, then press **Generate City**. It can be undone with Ctrl+Z.

### Level Debugger

The spawn director makes its own decisions every moment, so to tune a level I need to see why it does what it does. The Level Debugger shows the whole run as a timeline: the credits it has saved, the price of the group it is saving for, what it is doing at each moment, how many enemies are alive against the limit, and every group it sent. Below that are quick actions to jump to a stage, skip or restart it, give credits or spawn a group on the spot.

![Level Debugger: the director timeline during a run, with credits, what the director is doing, enemies alive and the controls](Docs/Media/level-debugger.png)

Open it with **Cylinder Shooter > Debug > Level Debugger**, then play the `GameDirector` scene.

## Running it

### Play the build
1. Download the latest build from the [Releases page](https://github.com/mk55a/VoxelCircuit/releases).
2. Unzip it and run the `.exe` inside. Windows only for now.

### Open the project
1. Clone the repository.
2. Open it with Unity 6000.3.26f1 or a newer Unity 6 version.
3. Open `Assets/Scenes/MainMenuScene` and press Play. In the editor, click the Game view first so it gets the keys.

### Controls
- Move: WASD or the up and down arrows. Boost: Space.
- Fire left: left mouse, J or the left arrow. Fire right: right mouse, L or the right arrow. Whichever way the ship is facing.
- Shockwave: K, E or middle mouse.
- Gamepad: left stick to move, A to boost, left and right triggers to fire, Y for the shockwave.
- Menu: left and right arrows to choose, Enter to select, Backspace to go back.

---

*Inspired by arcade arena shooters such as Resogun. Nothing is copied from it or any other game.*
