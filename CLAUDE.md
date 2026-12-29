# VoxelCircuit: project guide for Claude

Read this before changing anything. It holds the project's rules, architecture, art direction, decisions made so far
and the backlog. Keep it up to date when a rule or decision changes.

---

## 1. The project

**VoxelCircuit** is a side-view arena shooter on a wrap-around cylinder, made in **Unity 6 (6000.3.26f1), URP 17.3, C#**.
Ships and enemies are built from cubes (voxels) and break back into cubes when destroyed.

- Public GitHub portfolio project: `github.com/mk55a/VoxelCircuit`. Progress is pushed after each finished feature.
  The README is written in the owner's own voice (plain language, no sales tone, short sections). Don't rewrite it
  into marketing copy; change only what is asked.
- Inspired by Resogun (played two-player). **Not a clone**: the goal is that core feeling of a skill you build through
  repeated play, unpredictable enemies, intensity that rises and falls, and a real sense of reward. Nothing is copied
  from Resogun or any other game: no names, assets, layouts or designs.
- The owner designs the game and its systems, sets the architecture and code standards, and reviews, tests and
  integrates every change. A big goal is building their own tools for tuning and testing movement, attacks,
  animation, VFX and environment: everything from bare bones.

### Scope (where it is heading)

- A **10-minute survival mode**: a spawn director sends enemies in waves of rising and falling intensity, chosen by
  rules and a budget (enemy cap, cooldowns), so every run plays differently.
- **Several enemy types** built from shared, reusable components, flying in **formations**. Expect up to
  **100-150 enemies alive at once**, of mixed types.
- Player special move: the **shockwave** (built; the charge/build-up meter that unlocks it comes later).
- Planned: Gunner enemy (first multi-hit enemy), player death explosion (fire-like, with a shockwave ring),
  off-screen enemy indicators, hit-stop and screen shake, a playable Windows build.
- Long-term: the transparent arena glass doubles as a curved in-game canvas for messages (level started, failed),
  probably via a RenderTexture.

---

## 2. Rules (always follow)

### Code
1. **SOLID principles, game design patterns and clean code.** Systems must be flexible and reusable: one system for
   everything of a kind (e.g. one debris effect for everything destructible), not one-offs.
2. **Never create UI or objects at runtime.** No `new GameObject`, `AddComponent` or `Instantiate` of ad-hoc objects
   while the game runs. Use **prefabs** and **ScriptableObjects**. (Pools instantiating their own prefab up front are
   fine. Plain C# data objects such as a `MaterialPropertyBlock` are fine.)
   Editor-time tools (menu items that build or configure things once and save them) are fine.
3. Gameplay maths and state go in **`Game.Core`**: pure C#, no MonoBehaviours, unit tested.
   Unity components go in **`Game.Runtime`**. URP and render-pipeline code goes in **`Game.Rendering`**. Editor tools go in **`Game.Editor`**.
4. **Depend on interfaces, not concrete classes** (for example `IThrusterSource`, `IShockwaveEmitter`, `IFireInput`).
   Interface references in the Inspector use a `MonoBehaviour` field plus an `as` cast in `Awake`. Add an
   `OnValidate` that swaps in the right component when a GameObject is dragged in: dragging an object picks its
   *first* script, which caused real setup bugs.
5. **Tuning lives in ScriptableObjects** (`*Tuning`, `*Profile`, `CylinderConfig`) with `[Tooltip]`s that explain
   units and effect. No magic numbers in components.
6. **Validate in `Awake`.** On a missing or invalid reference, `Debug.LogError(..., this)` naming the exact field and
   what to put in it, then `enabled = false`.
7. **Shared services** are registered by **`GameInstaller`** (the composition root, execution order -100) in the
   **`ServiceLocator`**. Consumers resolve them in `Awake` (or `Start`). Optional services are optional fields on `GameInstaller`.
8. **Events (Observer pattern)** for reactions: for example `IDestructible.Destroyed` and the emitter's
   `Triggered`/`Released`/`Finished` events. Effects listen; the thing that is destroyed or fired does not know about them.
9. **No per-frame garbage.** No LINQ, allocations, closures or string building in `Update` on hot paths.
   Pool repeated spawns. Iterate registries backwards when an item can remove itself while you loop.
10. **Swept (continuous) hit tests for anything fast:** segment-vs-sphere for bullets, swept band for the shockwave.
    Never test only the end position.
11. **Frame-rate independent smoothing:** `1 - exp(-rate * dt)` or an exponential approach, never a raw `Lerp(a, b, k)`.
12. **Tests:** EditMode tests for every Core class (`Assets/Tests/EditMode`, assembly `Game.Tests`), PlayMode where
    behaviour needs the engine (`Game.PlayModeTests`). Update existing tests and stubs when an interface changes.
13. Code style: `sealed` classes; `private` serialized fields with `_camelCase`; read-only properties; XML `<summary>`
    on public types explaining *why*. Namespaces under `CylinderShooter.*`. **LF line endings, no BOM** (match the existing files).
14. **Preserve existing scene, prefab and asset configuration.** Prefer adding optional fields over renaming or
    removing serialized ones. Removing a field breaks the owner's Inspector setup and means redoing it by hand. When a
    rename is unavoidable, say so and give the re-setup steps.

### Performance
- **The game must hold 120 FPS** (8.3 ms per frame). No feature may cause frame drops. Recent measurements: about
  2.5-3.5 ms per frame. Profile **builds** (Development Build + Autoconnect Profiler), not Play Mode: the editor adds
  `EditorLoop` noise.
- Effects cost nothing when idle (for example the heat haze turns the camera's opaque texture on only while a wave runs).
- **No shadows** on player, enemies, bullets, debris or effects. The city is only a backdrop. Shadows are off in the
  URP asset. SSAO was removed, Opaque Texture is off by default, MSAA is off or low, Forward+ is on.
- Watch transparent overdraw (glass ring, two cloud rings, effects) and big particle bursts (kill bursts).
- Don't suggest ECS/DOTS: the enemy counts don't need it. The order is: profile, fix the algorithm, fix the content,
  remove spikes, then Jobs/Burst if still needed.

### Working with the owner
- Explain in **simple language**. Technical terms are fine, but explain them in brackets. Be thorough and in depth;
  the owner is learning and writes things up in their own words.
- **Setup steps must be click-by-click**: exact menu paths, which object gets which component, what goes in each field.
  Unity UI steps that sound simple (gradient editors, object pickers for meshes inside `.obj` files) have caused confusion.
  Offer an editor tool when a setup is long.
- **Dev log for every feature (owner's rule, 2026-11-30):** the owner writes up how the game was actually built. Each
  feature has `Docs/DevLog/NN-feature/log.md` (requirements, numbered decisions with who proposed/decided and why,
  optimisation measured in builds, dated progress, a **shot list**) and a `media/` folder; the index is
  `Docs/DevLog/README.md`. Start the log when the feature starts, add to it as work happens, and tell the owner which
  shots to take at each step (including building and uploading releases). Same honesty rules as the case study below.
- **Technical choices go in the dev log (owner's rule, 2026-12-23):** each log has a **How it works (technical)** part:
  the engineering choices behind the feature (e.g. "runs as a job on another CPU thread, so it doesn't hold up the frame"),
  why, what else was possible, what it costs, and what went wrong and taught us something. Simple language, terms
  explained in brackets. If it is worth telling the owner in chat, it belongs in the log too.
- **Record every change the owner asks for (owner's rule, 2026-12-22):** not only new features. In the feature's dev log (or a
  new one) write: how it was, what was noticed (in the owner's words), the cause, how it was fixed and why that way, and the
  result (measured or seen; empty until there is evidence). Measure or film the old version **before** changing it.
- **Keep only the recordings that matter (owner's rule, 2026-12-25):** in `media/` only the old version, what the owner noticed or asked for, and the final
  version. Options, comparisons and versions that were not used are shown in the chat, not saved; the log describes them in words.
- **Case study:** the owner is documenting how the game director / level design problem was solved. Whenever a requirement
  or decision about it changes, add an entry to `Docs/CaseStudies/GameDirector/decision-log.md` (never rewrite old ones;
  mark them *Superseded*), update `scenarios.md`, and copy `Docs/Design/GameDirector.md` into `history/` before a new
  version. Say honestly who asked for and who proposed what, and leave *Result* empty until there is real evidence.
  **When a decision is made or something is about to be replaced, remind the owner to take a screen recording first**, and say
  exactly what to show (scene, keys, what to look at) and which log entry it belongs to.
- **Suggest stupid ideas (owner's rule, 2026-12-23):** with every feature the owner suggests, also offer unusual twists that
  make it this game's own and not Resogun's, some of them deliberately silly. Say which one you would pick; the owner chooses.
- Before a big visual change, show options (mock-ups) and let the owner choose.
- **Copyright:** don't recreate existing ships, characters, logos or designs (for example the Swordfish II or the
  Endurance were declined); design original ones instead.

---

## 3. Architecture

### Assemblies and folders (`Assets/Scripts`)
| Assembly | Folder | Holds | References |
|---|---|---|---|
| `Game.Core` | `Scripts/Core` | Pure logic, in `UI/Menu/` (`IMenuInput`, `Dial/`), `Cylinder/` (`CylinderSpace`, `CylinderPosition`, `CylinderContact`, `CylinderMotion`, `Overlap`, `CylinderMeshBuilder`), `Player/Ship/` (`ShipMotor`, `ShipFacing`, `IShipTuning`; `Thruster/`: `ThrusterMath`/`ThrusterLevel`/`ExhaustState`), `Player/Boost/` (`BoostTank`, `BoostHeat`, `ScrapLayout`), `Player/Life/` (`PlayerLifeState` (+ `Dead`, `CompleteRespawn`), `ILivesReadout`), `Player/Death/` (`DeathSequenceState`, `IDeathSettings`), `Player/Shockwave/` (`ShockwaveFront`/`IShockwaveSettings`), `Scoring/` (`ScoreKeeper`, `BonusMultiplier`, `RollingCounter`, `BounceTrain`, `IScoreReadout`, `IKillReport`, `BestScoreBook`), `Combat/` (`Targets` (`IDamageable`, `ITargetRegistry`), `IDestructible`, `DestructionEvent` (+ `DestructionCause`, `IBlastTarget`), `IContactHazard`, `FireRateLimiter`, `FireSideSelector`), `Enemies/` (`DronePilot`, `Separation`), `Effects/` (`DebrisMath`, `PulseMath`), `Common/` (`ObjectPool<T>`, `ServiceLocator`) | UnityEngine (maths types) |
| `Game.Runtime` (root namespace `CylinderShooter`) | `Scripts/Runtime` | Components, in `Player/Ship/` (`ShipController`, `ShipBanking`, `ShipTuning`; `Thruster/`: `ThrusterExhaust`, `ExhaustProfile`, `IThrusterSource`), `Player/Input/`, `Player/Life/`, `Player/Shockwave/` (emitter, profile, `PlayerShockwave`), `Combat/` (`CombatInterfaces`, `TargetDummy`; `Weapons/`: `MainCannon`, `Bullet`, `BulletPool`, `WeaponTuning`), `Enemies/Chaser/`, `Enemies/Drifter/`, `Enemies/Formations/`, `Effects/Debris/`, `Effects/Pulse/`, `Camera/`, `World/` (`CylinderConfig`, `ICylinderTarget`; `Arena/`, `City/`), `Bootstrap/` (`GameInstaller`), `Debug/` (FPS overlay), `UI/Menu/` (`Dial/`: the main menu, UI Toolkit), `UI/Hud/` (`HudView`, `HudProfile`), `UI/GameOver/` (`GameOverScreen`), `Scoring/` (`ScoreService`, `ScoreProfile`, `PlayerPrefsBestScoreStore`), `Player/Death/` (`PlayerDeathSequence`, `DeathProfile`) | Game.Core, InputSystem |
| `Game.Rendering` | `Scripts/Rendering` | URP renderer features and screen effects: `Outline/*`, `Shockwave/ShockwaveScreenEffects` | Game.Core, Game.Runtime, URP Core/Universal runtime |
| `Game.Editor` | `Scripts/Editor` | `ProjectPaths` (every asset path the tools and tests use), `SceneBuilders/`, `Arena/`, `City/`, `Environment/`, `UI/` (`DialMenuBuilder`, `HudBuilder`) | |
| `Game.Tests` / `Game.PlayModeTests` | `Assets/Tests/EditMode`, `/PlayMode` | Tests | |

Dependency direction: Core ← Runtime ← Rendering. Core never references Unity components. Runtime never references URP.
Namespaces were **not** changed by the folder reorganisation (for example `ShipController` is still in `CylinderShooter.Ship`).

### Asset folders (the owner's organisation rules)
- **`Assets/Materials/<Category>`**: every material, and only materials. Categories: `Player`, `Enemies`, `Combat`,
  `VFX`, `City`, `Environment`, `Arena`, `Rendering`, `UI`.
- **`Assets/Tuning/<Category>`**: every tunable ScriptableObject and Volume profile. Categories: `Player`, `Enemies`,
  `Formations`, `Effects` (debris, pulse, shockwave Volume profiles), `World` (`CylinderConfig`), `UI` (`DialMenuProfile`,
  `HudProfile`, `GameOverProfile`), `Scoring` (`ScoreProfile`). New `*Tuning`/`*Profile` assets go here.
- **`Assets/Prefabs/<Category>`**: `Player` (Ship, Shockwave, PlayerDeath), `Enemies`, `Combat`, `UI` (Hud, GameOver). City building prefabs stay in
  `Art/City/Prefabs` (the README points there).
- **`Assets/Art/`**: raw art only (meshes, textures, shaders, voxel JSON).
- **`Assets/UI/<Feature>`**: UI Toolkit files: UXML, USS, PanelSettings, the runtime theme (`UI/UnityDefaultRuntimeTheme.tss`)
  and RenderTextures that UI draws into. **All UI is built with UI Toolkit** (owner's choice, 2026-11-30), not uGUI. **`Assets/Settings/`**: URP assets, input actions.
- **Scripts** go in a folder named for what they are for, nested from general to specific: shared ship code in
  `Player/Ship/`, thruster-only code in `Player/Ship/Thruster/`. Core mirrors Runtime's folders.
- Move files with Unity, or with their `.meta` files, so references survive. When a path in code changes, change it in
  `ProjectPaths`. On Windows, folder names are case-insensitive: renaming only the case of a folder needs two steps.

### Cylinder space (the core idea)
- Every object stores a **`CylinderPosition`** (angle in radians, always wrapped, plus height). World:
  `(r·sin a, h, r·cos a)`. **Screen-right is `-Tangent(angle)`** (decreasing angle). Outward points toward the camera.
- Wrap-around needs no teleporting. Use `CylinderSpace.ShortestDelta` for anything across the seam.
- `CylinderConfig.asset`: radius **60**, heights **-6..6**. The camera is `CylinderFollowCamera`: outside the ring,
  distance 22, height follow, look-ahead.
- **Side-on rotation:** the ship uses `LookRotation(forward, Vector3.up)`. Chasers, bullets and the shockwave use
  `up = Cross(direction, Outward)` or an equivalent, so the model's side faces the camera. The models are made to be seen from the side.

### Systems in place
- **Ship:** `ShipController` (fixed-step motor, interpolated render position, implements `ICameraTarget`,
  `IAimSource`, `IThrusterSource`), `ShipBanking` (model roll), `PlayerLife`/`PlayerLifeState` (lives, respawn,
  invulnerability incl. `GrantInvulnerability`), `PlayerContact` (swept contact with `IContactHazard`s, LateUpdate order 100).
- **Ship designs (dev log 12):** one ship object, several ships: `ShipDesign` SO (`Tuning/Player/Ships`: `Ship_Shard` = default, dark blue
  arrowhead; `Ship_Beetle` = dark metal, green streaks, slower via `ShipTuning_Beetle`; `Ship_Kestrel` = the first ship) and `ShipLook` on the
  Ship prefab, order -50, which puts the design on before the others' `Awake`. Fly another: Ship in the scene > Ship Look > Design.
  **Every ship is 2.2 m long** (owner: no different UI sizing), so its cubes are 0.076 m. Models: `Tools/VoxelModels/player_ships.py`,
  then *Cylinder Shooter > Player > Set Up Ship Designs* (re-bakes the forming cubes). Keep thrust / drag above the top speed.
  A design can bring its own `ExhaustProfile` (flame material, nozzle height), engine vapour and bullets (`BoltVapourProfile` with a material);
  empty = the prefab's. Beetle: **green bullets, dark green, heavy, cylindrical flame** (owner): `VoxelCircuit/Heavy Exhaust`, `Beetle_Exhaust`,
  `Bullet_Green`. Gauge, shock cone and outline stay cyan for every ship.
- **Input:** `InputSystemShipInput` (order -100) implements `IShipInput`, `IFireInput`, `IShockwaveInput`. Bindings are created in code.
- **Combat:** `MainCannon` (`IWeapon.TryFire(direction)`), `Bullet` (swept `Overlap.SegmentSphere`),
  `BulletPool` (`ObjectPool<Bullet>`), `WeaponTuning`, `TargetRegistry`. Look (dev log 10): a plasma bolt that boils off gas and
  turns to vapour where it ends: `BoltVapour` (Core), `BoltVapourRenderer`, `Bullet_Plasma` profile and material,
  `VoxelCircuit/Bolt` (one quad; the trail's age follows from the distance, nothing is stored).
- **Fire controls:** left mouse / J / left arrow / LT fires **screen-left**, right mouse / L / right arrow / RT fires **screen-right**, one side at
  a time (the most recent press wins), **independent of where the ship faces**. Bullets inherit ship velocity only in the travel direction.
- **Shockwave** (player special move, key **K** / E / middle mouse / gamepad Y):
  - `ShockwaveFront` (Core): an **expanding ring** centred where it was triggered: **o** (ship-sized ring, build-up
    `FormDuration` 0.5 s, already killing) → **O** (grows; the ship is its centre, a border only stops the side that touches it) →
    **( )** (while thrown outward both halves open, over `FlattenDistance`, into **the same shape from border to border wherever it was triggered**, owner). Each half is
    half an ellipse; its trail is kept shorter than its distance from the centre so the halves never cross (no "X").
    The halves meet on the far side. The kill band is swept just behind the front, so enemies appearing where it already passed survive.
    Only active registered targets are hit, so enemies still spawning will be ignored once spawn-in registers them only when active.
  - `ShockwaveEmitter` (scene object, registered via `GameInstaller` as `IShockwaveEmitter`, events `Triggered`/
    `Released`/`Finished`): places the two wave strips at the middle of each front and sets the shape values on every renderer
    under them. **Look (dev log 16, owner chose "plasma front"):** the shaders lay the strip on the wall and work out **per pixel how many metres
    behind the front it is** (`ShockwaveBehind` in `ShockwaveCommon.hlsl`, same half ellipse as `ShockwaveFront.LagAt`): a **thick** hot edge (owner), cyan and never white, torn
    threads of gas that hang in the air and cool from cyan to deep blue. Edge Width / Edge Glow Reach / Hot Gas Behind The Edge on
    `Materials/VFX/Shockwave`, in metres. `ShockwaveBounds` (Core) gives Unity the box of the shaped wave, else half of it vanishes when the front leaves the screen.
    Mesh `Art/VFX/Shockwave_Band.obj` (flat strip, X -1..0, Y -0.5..0.5). Prefab hierarchy:
    `Shockwave` (emitter) → `Wave Right`/`Wave Left` → `default` (plasma, `Shockwave` material,
    assigned in the emitter) → `Haze` (child, same mesh, `Shockwave_Haze` material: bends the light at the front).
  - `PlayerShockwave` on the ship: triggers it and grants about 0.6 s invulnerability, so it always saves you from an imminent hit.
    **Stock (dev log 17):** `ShockwaveSupply` (Core), `ShockwaveStock` (scene object, `GameInstaller`), `Player/ShockwaveSupply` profile: start 2, one per 50 kills, at
    most 3 (kills while full don't count). `IShockwaveStock` gates it here; a scene without a stock has no limit.
  - `ShockwaveScreenEffects` (Rendering): blends authored Volumes over time (vignette and a lens thump; white-out, bloom and colour
    fringes are switched off in the profiles: no white flash, owner) and switches the camera's
    opaque texture on only during a wave (for the heat haze).
  - `ShockwaveProfile` SO (`Player_Shockwave`): build-up (`FormDuration` 0.5, `FormRadius` 1.2, `FormDistance` 4),
    travel (`Duration` 1.4, `EaseOut` 2.2), kill band (`Thickness` 5, `Damage` 1000), shape (`CurveDepth` 3,
    `FlattenDistance` 14), visuals (glow-over-time curve peaking at release, `VisualLength`, padding, fade).
- **Power-ups (dev log 07):** `PowerUpDrop` (`Prefabs/Player/SupplyDrone`, listed in `GameInstaller`'s Power Ups) counts the
  player's own kills (`IKillReport`, `Shot` only), flies in once per run from above the screen, hovers until the ship flies
  through it (swept), then gives its `PowerUpEffect` asset and leaves. `PowerUpDropState` (Core) has the phases;
  `Tuning/Player/PowerUpDrop_TwinShot` the numbers (40 kills). First effect: **twin shots**, `MuzzlePowerUp` ->
  `MainCannon` as `IMuzzles` (one bullet per muzzle height). Kept for the rest of the run, also after losing a ship (owner's
  rule). **The ship's look never changes with a power-up** (owner's choice, 2026-12-23). Models: `Tools/VoxelModels/supply_drone.py`.
  Set up with *Cylinder Shooter > Player > Add Twin Shot Power-Up To Open Scene*. **Health** (`ExtraShipPowerUp`, +1 ship,
  shiny green `HealthDrone`) and **shield** (`ShieldPowerUp`, 8 s) come again (`Kills Between`; 0 = once per run).
  `PlayerShield` (own scene object that follows the ship, `IPlayerShield`, field `Shield` on `GameInstaller`; `ShieldState`
  in Core, `Player_Shield` profile, `VoxelCircuit/Shield`) grants invulnerability and widens `PlayerLife.ContactRadius`, so
  enemies burst on the bubble. Set up with *Add Health And Shield Power-Ups To Open Scene*; shared code in
  `PowerUpSetupTools`. The glint on the green drone is Gameplay Toon's optional `_GAMEPLAY_SHEEN` (pickups only).
- **Boost (dev log 09):** `BoostTank` (Core, numbers on `ShipTuning`): held, 4 s in a full tank, refills by bonus / 360 per
  second (cap 3x: owner wants 6-7 full boosts per 20 min at 2x). Empty + a new press = **credit**: spends the bonus
  (`IBonusAccount`, `ScoreService`) at 0.30x/s. `BoostRam` and `BoostGauge` (scene object `PlayerBoost`, `Player_Boost` profile,
  two fields on `GameInstaller`): invincible, `PlayerContact.RamRadius` rams `IRamTarget`s (`DestructionCause.Ram`; use
  `cause.IsKill()`, never `== Shot`). **No blast at the end** (owner): a few caught cubes (`ScrapLayout`) fly on and fall.
  `BoostHeat` (0-1, by metres boosted) drives the shock cone (`VoxelCircuit/Shock Cone`: **small, round, hugging the nose**, owner) and the flame (blue to white). Gauge:
  **thin, see-through, two soft colours, left to right, ship inside it, never grows; the flame may reach out** (owner). Set up with *Cylinder Shooter >
  Player > Add Boost Ramming And Gauge To Open Scene*. New enemies must implement `IRamTarget` (`PooledEnemy` does).
- **Enemy looks (dev log 13):** one family (owner chose Chaser, Gunner, Bomber): **what bursts, rams or cuts is loose pieces round a bright core**
  (Bomber, Chaser = a drone with four fins, Lancer), **what shoots is a fat shell of plates with a barrel** (Gunner, Spitter). 7.6 cm cubes (Chaser 6.6: 13% smaller, owner). All models:
  `Tools/VoxelModels/enemies.py` (the size limits are in its header, `EnemyLookTests` checks them), then *Cylinder Shooter > Enemies > Set Up Enemy
  Looks*. **The Chaser is a racing drone that looks flown by a person (owner, dev log 15):** no top, only its nose turns, no
  rolling or drilling. `DronePilot` (Core; reacts late, brakes, overshoots, every pilot differs, warns 0.4 s then lunges, at most 2 at once; all on
  `ChaserTuning`) flies it; `DroneFins` + `ChaserFins` show braking and the warning on four hinged fins. Movement that looks "coded" (constant speed, instant
  reaction, all alike) was rejected. Models in several pieces need `VoxelParts` for the spawn-in bake.
  The rolled-up Hive shell (`bomber_b` in `ArtSource/Ideas/enemy_styles.py`) is saved for a later enemy.
- **Enemies never line up exactly (owner's rule, dev log 14):** what you see is what you fight; a little overlap is fine. `Separation` (Core) moves free
  Chasers apart (`Keep Apart` 1.1 m on `ChaserTuning`) after they have steered. Use it for every new enemy that chases the ship.
- **Enemies:** `Chaser` (steering, formation slot), `Drifter`. Both implement `IDamageable`,
  `IContactHazard` and `IDestructible`; they deactivate on death (pool-friendly).
- **Formations:** `FormationDefinition` (SO), `FormationMotion`, `FormationTestSpawner` (debug sandbox: **F** spawns, **R**
  clears; Chaser-only pool inside it; spawns hidden off-screen or behind the arena, with `_hiddenBeyondDistance` for the glass arena).
- **Lancer (dev log 05):** `Enemies/Lancer/`: stands on the base ring (`IDeckMounted`: `EnemySpawner` puts it on the deck,
  height from `SpawnPlacement`'s Arena Border) and never moves. `ChargedBeam` (Core, reuses `ProximityFuse`): Idle →
  Charging (harmless blinking line, 1 s, when the player is within 30 m) → Firing until destroyed. The beam is an
  `IBeamHazard` in `ContactHazardRegistry.Beams`; `PlayerContact` tests it swept (`CylinderContact.SweptSphereBeam`), so
  only the player is affected. `BeamEffect` + `VoxelCircuit/Beam` draw any `IBeamSource`. 3 hits: `HitFlash` flashes any
  `IHitReporter` (`_FlashColor` in Gameplay Toon). *Cylinder Shooter > Enemies > Build Lancer And Add To Spawn Test Level*
  makes the assets and adds its cost and stage rows (only what is missing); model from `Tools/VoxelModels/enemies.py`.
- **Spitter and enemy shots (dev log 05):** `PooledEnemy` is the base class for new enemies: place,
  health, pooling, contact; the enemy adds only `Prepare`/`OnPlaced`/`Attack`/`OnRemoved`/`FacingAt`. `MountedEnemy` adds
  standing on the border (Lancer, Spitter). Shooters run a `VolleyCycle` (Core): warn, fire once or as a burst, rest. The
  Spitter fires 3 non-stop from spawn to death. The **Gunner** flies in a slow formation, turns to the player (`AimMath`)
  and fires bursts. **Enemy shots are slow obstacles that limit where the player can fly, not attacks meant to hit**
  (owner's rule). `IDeckMounted.CanHang` makes the spawner hang it under a beacon when the
  upper lane is asked for. **Enemy shots are shared by all enemy types** (owner's rule): `Combat/EnemyShots/`:
  `IEnemyShotPool.Get()`, then `EnemyShot.Hold(profile, ...)`, `SetCharge`, `Launch()`; each shooter has its own
  `EnemyShotProfile`. A shot is an `IProjectileHazard`: the player's swept contact test covers it, and stages don't
  count it as alive. The scene needs an `Enemy Shot Pool` on `GameInstaller`: *Cylinder Shooter > Enemies > Build Spitter
  And Add To Open Scene*. Gunner: *Build Gunner And Add To Open Scene*.
  Setup code shared in `EnemySetupTools`/`EnemyShotSetup`; models from `Tools/VoxelModels/enemies.py`.
- **Spawning (dev log 06):** `GroupPlanner` picks the side (`SideBalance`: mostly the one that has had less lately), then
  the lane (without pincers never one just entered from the other side: the lane changes, **not** the side). `SpawnPlacer`
  puts the nearest member just past the **normal** screen edge (`ScreenEdge`, boost view ignored), allowing for the ship's
  flight while the group forms; when taken: other heights, up to 10 m further out, then the group waits. Never far away.
  Enemies then **materialise**: `FormingGroups` keeps them inactive in the pool (`EnemyPool.Reserve` counts them) and shows
  a `SpawnInEffect` (`VoxelCircuit/Spawn In`, mesh of loose cubes per enemy); `SpawnInTimeline` (Core) has the timing: one
  alone takes 0.7 s; a formation builds up **one member after another** (owner's rule, at most 2 s) and activates together. `IFormationMember.SpawnRotation` gives the pose. Set up or re-bake after changing a model:
  *Cylinder Shooter > Enemies > Set Up Spawn-In Effect*. Tuning: `Director/SpawnPlacement`, `Effects/SpawnIn_Enemy`.
- **Destruction:** `IDestructible.Destroyed(DestructionEvent)` → `ShatterOnDestroyed` → `IDebrisEmitter` (`VoxelDebris`:
  one shared world-space particle system, cube mesh, floor-plane collision, `DebrisProfile` SO, `VoxelShape` reads
  `*_Voxels.json`). Debris never flies into the city: `DebrisMath.KeepOutOfArena` turns the inward part of each throw
  toward the camera (`Off The Ring` on the `DebrisProfile`). It lands only on the base ring (`RingDeck`, same layout as the
  baked mesh, missing plates are holes; `DebrisLanding` in Core, run by `DebrisLandingJob` with Burst) and falls past it
  elsewhere, when `Border` on the scene's `Voxel Debris` is set; empty = endless flat floor (dev log 08).
  `PulseOnDestroyed` → `IPulseEmitter` (`PulseEmitter`: flash, ring, sparks; `PulseProfile`).
  Enemy kills (dev log 11) all go through `Pulse_Vaporize`; `PulseProfile.For(cause)` picks: **shot = the ship explodes, hot pink**
  (`Explosion_Kill`, `VoxelCircuit/Enemy Explosion`: flash, fireball, pops, fragments; hyper reactive, brightest on the first frame),
  **rammed or burst on the shield = blue plasma** (`Pulse_Ram`, `VoxelCircuit/Plasma Burst`). Never the player's yellow, and **no white
  ring or flash anywhere in combat** (owner); the Bomber's blast is a bigger pink one (`Explosion_Blast`). `LiveBursts` (Core, at most
  48), `BurstProfile`, `BurstBatch` (one instanced draw call per kind, no scene set-up). Set up with *Set Up Kill Explosions*.
- **Exhaust:** `ThrusterExhaust` reads any `IThrusterSource`. Thrust level 0 = idle, 1 = cruise, 2 = boost; above cruise
  speed it follows leftover boost speed. Rise and fall rates differ. `ExhaustProfile` SO; the flame is
  one camera-facing quad with `VoxelCircuit/Exhaust`: realistic burning gas (core, shock diamonds, torn sheath; the script adds up
  `_Flow`). Above cruise speed `VapourTrailRenderer` (Core `VapourTrail`: puffs with drag and spread, `VapourProfile` SO,
  `VoxelCircuit/Vapour`) leaves engine vapour and a streak from each wing tip. Set up on the Ship prefab with *Cylinder Shooter >
  Player > Set Up Exhaust And Vapour On Ship Prefab* (done). Shared noise: `VapourNoise.hlsl`. No spark particles (owner).
- **Arena:** `CylinderBand` ([ExecuteAlways] procedural wall/ring meshes; `_faceInward` for rings seen from inside),
  glass arena ring (`ArenaGlassBuilder`). The old opaque test-section builder and its textures were removed.
- **Arena border (dev log 05):** a solid base ring below, an open sky above. `ArenaRingLayout` (Core) decides the ring's
  blocks, *Cylinder Shooter > Arena > Add Arena Border To Open Scene* (`ArenaBorderBuilder`) bakes them into 24 arcs
  (`Art/Arena/Arena_Ring.asset`) and makes `Prefabs/Arena/ArenaBorder` (Base Ring, 32 Beacons, Top Field), then connects
  it to the scene's ship; run it again after changing baked values on `Tuning/World/ArenaBorderProfile`. `BorderField`
  lights up a patch of cells over the ship near the top limit (`BorderProximity`, `VoxelCircuit/Border Field` shader:
  cool white, only the near side drawn). The beacon comes from `Tools/VoxelModels/beacon.py`; ring and beacons share its
  palette and the `Arena_Border` material. **Never a matching top ring**: the owner found it small and constraining.
- **City:** modular voxel kit (`Art/City`: bases, shafts, setback, crowns; 0.5 m voxels, 4 m grid, 4 m height steps,
  one shared `City` material/palette + `City_Emission` for lit windows), `CityGenerator` + editor.
- **Main menu (`MainMenuScene`, first in the build): the tunnel dial** (dev log 01, decisions 20 and 21). **Never the city in it** (owner). A big dial at the right with the
  words round its left edge (UI Toolkit: `UI/Menu/DialMenu.uxml` + `.uss`), inside it a tunnel of cubes with the player's ship. One player; **two players come later** (owner; design: two
  pointers on one dial). Code in `UI/Menu/Dial` (Core and Runtime): `DialMenu` decides (screens, chosen word, `IDialNavigator`), `DialMenuView` draws the words, `MenuTunnel` the
  tunnel (`VoxelCircuit/Menu Tunnel`: one mesh, all placed in the shader) and fits the camera to the dial with `DialProjection`, `MenuShip` the ship. A screen is a `DialScreen`
  component with a list of words; what a word does is one `IDialAction` component (`Dial/Actions`), a line that changes is an `IDialDetail`. Tuning: `UI/DialMenuProfile`, colours on
  `Materials/UI/Menu_Tunnel`. The menu runs on unscaled time.
  **Ship choice:** `ShipRoster` (`Tuning/Player/Ships`) lists the ships; `MenuServices` registers `IShipChoice` (saved per player, `ShipChoiceBook`), it survives into the level and
  `ShipLook` flies it. A level played on its own in the editor uses `ShipLook`'s Design. New ship = new `ShipDesign` (with Display Name) + roster + a word in the UXML + `DialMenuBuilder`.
  Rebuild with *Cylinder Shooter > UI > Create Or Reset Main Menu Scene* (never touches UXML/USS, tuning, materials). `DialMenuUxmlTests` check the names.
  In the editor the Game view must have focus for menu keys; `MainMenuKeyboardTests` press real keys on a virtual keyboard.
  The glass ring menu it replaced was deleted on 2026-12-26 (owner); it is in git before that. `InputSystemMenuInput` and `IMenuInput` are also used by game over.
- **Scoring and HUD:** only kills by the player score (`DestructionEvent.Cause == Shot`; crashes and mines going off by
  themselves don't). `EnemyPool` (`IKillReport`) reports each kill with the enemy's **Kill Score** (`EnemyDefinition`,
  Chaser 50, Bomber 100). `ScoreService` (registered by `GameInstaller` as `IScoreReadout`) adds kill score x bonus,
  rounded to 10, and raises the bonus once per frame by that frame's kills (+0.01 each, no cap). A keep timer
  (`ScoreProfile`: green 5 s, yellow 7 s, lost at 10 s, not shown) and getting hit drop it to 1.00x. The HUD
  (`Prefabs/UI/Hud`: UIDocument with `UI/Hud/Hud.uxml` on `Screen_Panel` + `HudView`, `HudProfile`) shows the score top
  right (digit labels from cached strings, rolling faster the further behind, 5 digits minimum) and the bonus top centre
  (USS classes `bonus--idle/building/warning/critical`, blinking, a bounce per 2 steps). *Cylinder Shooter > UI > Add
  HUD To Open Scene* adds both to a level scene; GameDirector has them.
  **Look (dev log 17, owner chose "Heat"):** no captions, no "+points", no ship icons. `StockView`: one white cross + ships, `( • )` + shockwaves (icons drawn with
  `Painter2D`). `BonusView`: grows with its value, blinks red, then is simply 1.00x again (**no shaking, no falling number**, owner). Fonts in `UI/Fonts` (OFL).
- **Player death and game over:** `PlayerDeathSequence` (`Prefabs/Player/PlayerDeath`, `DeathProfile`) listens to
  `PlayerLife.Destroyed`: slow motion (0.15x) while a fireball swells for 0.35 s, then at the burst the speed snaps
  back (restoring the speed it started from), the fireball (`VoxelCircuit/Death Blast`: a ray-marched volume of gas that cools
  and fades: **bright yellow, white glowing centre, never blue, never dark smoke** (owner), `FireballGas` in Core, lumps from
  `Art/VFX/Fireball_Noise`, about 1 to 1.7 ms; the glow outlives the sequence; hidden child; `BlastFragments` throws 2-5 burning
  pieces past the blast by the bonus before the hit, looks only) grows to the blast radius (9 m) and burns away, destroying every `IBlastTarget` it reaches
  (`DestructionCause.Blast`: debris only, no pulse, no score, mines just pop), and the next ship can be flown **5 s after the hit** and is
  invulnerable for 5 s (owner; `PlayerLifeTuning`, one countdown in `PlayerLifeState`). `ShipReforming` (on the same prefab) shows
  it forming out of its cubes in the last 1.2 s with the enemies' `SpawnInEffect` (re-bake after changing the ship's model:
  *Cylinder Shooter > Player > Set Up Ship Re-Forming*). Until then **enemies carry on** (`ShipController.IsPresent`: nothing
  chases or aims at the empty spot) and **the director spawns and saves nothing** (`IPlayerWatch.IsPresent`). Lives count ships including the one flying (LIVES x3 = 3 ships); losing the last
  (on LIVES x1, lives reach 0) sets `PlayerStatus.Dead` (tuning `End Run When Out Of Lives`) and
  the sequence's `Finished(true)` opens `GameOverScreen` (`Prefabs/UI/GameOver`, `UI/GameOver`): score, best per scene
  (`BestScoreBook` + PlayerPrefs, NEW BEST), Replay / Menu with Left/Right + Enter. **Look (dev log 17):
  clean and sleek, never voxel (owner):** `GameOverTimeline` (Core) brings the parts in, `GameOverCamera` swings the camera along the ring (`OrbitView`: blends angle, distance and
  height), the game slows to a stop, `ShipDesign.Portrait` shows the ship flown (*Cylinder Shooter > Player > Take Ship Portraits* after changing a model); all numbers on
  `UI/GameOverProfile`. **UXML
  comments must never contain `--`** (the whole file then loads empty); `HudAndGameOverUxmlTests` guard the names.
- **Environment:** `Sky_LowCloud` panoramic skybox, two inward cloud rings (`EnvironmentBuilder` menu,
  `VoxelCircuit/Cloud Band` shader: unlit, no fog, UV drift), linear fog, warm street lights, moonlight parented to the camera.

### Rendering and shaders (`Assets/Art/Shaders`, `Art/Environment`)
- `VoxelCircuit/Gameplay Toon`: **the shared look for ship and all enemies**. Two flat light bands from the main light
  with a **minimum brightness**, team-coloured **rim (fresnel)**, optional emission, **no specular, no reflections, no
  shadow caster**, optional fog. Its `GameplayOutlineMask` pass feeds the outline.
- **Outline:** `GameplayOutlineFeature` (renderer feature on `PC_Renderer`, Render Graph API): mask pass on the
  **Gameplay** layer, depth-tested against the scene, then a full-screen composite (`VoxelCircuit/Internal/Gameplay
  Outline Composite`, `Thickness` in px). The colour comes from each material's `_OutlineColor`.
- `VoxelCircuit/Menu Tunnel`, `VoxelCircuit/Menu Backdrop`, `VoxelCircuit/Menu Glow` (main menu: the tunnel, the dark behind it, the ship's engine light).
- `VoxelCircuit/Exhaust`, `VoxelCircuit/Shockwave` (+ `ShockwaveCommon.hlsl`), `VoxelCircuit/Shockwave Haze`
  (samples `_CameraOpaqueTexture`, so it only bends opaque objects), `VoxelCircuit/Cloud Band`.
- Post: Global Volume with Bloom (threshold about 1.3, low intensity: only deliberately bright things bloom), Tonemapping,
  Color Adjustments, Vignette.

---

## 4. Art direction

- **Voxel** ships, enemies and city. A cyberpunk night city inside a **transparent glass cylinder**; the ship flies on
  its border. Building bases are the floor where debris lands.
- **Mood: "low cloud, city glow."** Heavy overcast lit from below by the city, warm purple haze, no stars.
  Buildings stay **grey**, lit by scene lights; about 12-25% of windows are lit warm amber. Street lights are warm
  (`#FF8A4C` / `#FFB35C`). **No violet or magenta lights**: that is the enemies' colour.
- **Colour language:** player = **cyan/blue** (ship `Shard`, bullets, exhaust, shockwave). Enemies = palette C,
  **hot magenta** (`#D62478` body, `#FF8028` secondary, `#343246` structure, `#FFDC78` accent). Gameplay must always
  be the clearest thing on screen.
- **Ship look:** stands out without glow or shiny reflections (a metallic look comes from the palette, not specular).
  Glow comes only lightly from the exhaust and grows on boost.
- **Models and city are voxel; effects are realistic, and so is their physics** (owner, 2026-12-24): smooth moving gas, fire and
  light, no stepped or blocky effects. Debris stays cubes: it is pieces of the models. Done so far: exhaust, vapour, shock cone, death
  fireball, player bullets, kill explosions, shockwave. Still in the old blocky style: clouds, the pickups' pulses, beams. Ask before changing those.
- **Rejected for now:** bullet impact bursts on every hit (too heavy), recoil, muzzle flash, exhaust spark particles.
  Hit feedback for tougher enemies goes **on the enemy** (a hit-flash component listening to damage), not the bullet.

### Art pipeline
- Voxel models are generated by **Python scripts** (outputs: OBJ with hidden faces removed and **X negated**, because
  Unity's OBJ importer flips X; a palette PNG (8 px per slot) and an emission PNG; an editable `.vox` in `ArtSource/`;
  `*_Voxels.json` per-cube data for debris). Pivot: bounding-box centre for ships, bottom centre for city pieces.
- `Tools/CityKit/city_kit.py` (city kit), `Tools/ArenaTextures/gen_arena_textures.py` (arena textures).
- Palette and emission textures import as **Point filter, no compression, no mipmaps**.
- Materials embedded in `.obj` imports are read-only: extract one material and remap the others to it.

---

## 5. Decisions log (keep these)
- Side-view game: models face the camera side-on; banking shows top and bottom.
- Bullet tunnelling was fixed with swept segment-vs-sphere tests. Trail length × fire rate decides whether trails merge (`Bullet_Plasma`: Trail Seconds 0.07, merges above 0.14). Judge effect sizes at the normal camera distance, not in close-ups (the first plasma bolts were too big for the owner).
- Glass arena: the spawner counts far points as hidden (`_hiddenBeyondDistance` ≈ 102), because an opaque arena is no longer there to hide spawns.
- Shading option **D** for all gameplay objects: toon bands + minimum brightness + rim + outline.
- Heat haze, not lens distortion, is the shockwave's main distortion (a small lens thump at release is optional).
- Shockwave: weighty 0.5 s build-up, but the attack and kill zone exist from frame one and the player is invulnerable
  during it. The player keeps control while it builds.
- Moonlight is parented to the camera so lighting is consistent all around the ring.

## 6. Current state (update as it changes)
- 2026-11-23: project reorganised (see "Asset folders" in section 3) and unused assets removed (URP template
  leftovers, `SpaceFighter.fbx`, stray materials, the old arena textures and `ArenaSectionBuilder`). After it:
  EditMode 153/155 (the two failures are listed in section 8), PlayMode 21/21.
- Next: the **survival director** (backlog 3), built and tested in the new `GameDirector` scene. The owner chose it
  before formation spawn-in and the enemy pool. Design: `Docs/Design/GameDirector.md` (version 6: Level → Waves → Stages, a credit director, situations, difficulty modes).
  **Built (2026-11-25):** steps 1 and 2. `Core/Levels/` (`LevelRunner`, `IWaveRunner`, `StagedWaveRunner`, `StageRunner`, end
  rules, `IRunEvents`), `Runtime/Levels/` (`LevelManager`, `LevelDefinition`, `WaveDefinition`, `StandardWaveDefinition`,
  `StageDefinition`), `Runtime/Debug/` (`IRunDebug`), `Editor/Levels/` (Level Debugger window, tuning snapshot, setup menus),
  sample level in `Tuning/Director`. EditMode 189/191 (same two failures), PlayMode 27/27. The window has not been tried by
  hand yet.
  **Built (2026-11-26):** step 3, spawning. `Core/Levels/Spawning/` (`SpawnGate`, `SquadScheduler`, `EnemyRoster`),
  `Runtime/Enemies/Spawning/` (`EnemyPool`, `EnemySpawner`, `EnemyDefinition`, `SpawnPlacementProfile`),
  `Runtime/Levels/SquadDefinition`; stages have Allowed Enemies and Scripted Squads, waves a Roster (empty = nothing allowed).
  `Tuning/Director/SpawnTest/Level_SpawnTest` is the level GameDirector plays. EditMode 202/204, PlayMode 31/31.
  **Not built:** threat and the director choosing squads (step 4), squad size ranges, carry-over, signals, seeds, music.
  **Built (2026-11-27): design v4.1, the credit director.** Replaced scripted squads, `SquadDefinition`, Role, Intensity,
  Roster and Allowed Enemies. `Core/Levels/Director/` (`SpawnDirector`, `GroupPlanner`, `CreditWallet`, `VarietyMemory`,
  `WeightedPick`, `LaneTracker`, `StreakMeter`); `EnemyCostTable` (cost per level), formation/entry lists on
  `EnemyDefinition`, `PlayerWatch`; stages hold credits, spending, max alive, sides, lane focus, pincer and one enemy list.
  Menu *Cylinder Shooter > Director > Create Or Reset Spawn Test Level* rebuilds `Level_SpawnTest`. Not playtested.
  Not built: entries from above/below, adaptive group size, credits on player death.
  **Built (2026-12-29): design v5** (decisions 28 to 37). `_pressureAtStart`/`_pressureAtEnd` per stage (`StagePressure`; none in use yet), a kill
  streak judged by a share of what the stage sends (`Streak Share`, `Streak Counts`; off in Rest; only the player's kills, `IKillFeed.KilledByPlayer`),
  and **Easy / Experienced / Hard** (`DifficultyProfile` in `Tuning/Director/Difficulty`, on the Level Manager's *Difficulty*; empty = as designed).
  `DifficultyStage` wraps the stage for the director: read `SpawnDirector.Stage`, not the asset, for what is really played. EditMode 437/438,
  PlayMode 96/96. Not played by hand. **The director never eases off for a struggling player** (owner). `Level_SpawnTest` becomes Level 1 once it feels solid (owner).
  **Built (2026-12-29): the Level Plan window** (decision 38; *Cylinder Shooter > Director > Level Plan*). `Core/Levels/Planning/`: `LevelSimulator` plays
  the real director with stand-ins, `TensionRecorder` measures simulated and real runs alike (tension = cost of the enemies alive), `TensionCurve` averages them
  stage by stage. `Editor/Levels/Plan/`: the window, `TensionChart`, `RunRecorder` (records every run in the editor). Guessed enemy lifetimes:
  `Tuning/Director/LevelPlan`. Keep the director free of Unity calls, or this stops working. EditMode 453/454. Not used by hand.
  `GameDirector` has 5 hand-placed enemies (2 Chasers, 3 Drifters) that keep WarmUp from ending; the owner decides. Next: a seed box.
  **Built (2026-12-29): situations, design v6** (decisions 39 to 43; owner's idea). A stage with a *Situations* list sends whole attacks (`SituationDefinition`: sides, `EnemyJobs`, smallest and
  full credits, own formations), the next one as the last one is nearly cleared; without a list it plays as before. `Core/Levels/Situations/`: `SituationPlanner` (pick, strength, fill),
  `SituationRunner` (when). Shared numbers: `Tuning/Director/Situations/SituationRules`. Every new enemy needs its **Jobs** on its `EnemyDefinition`. Test level: `Level_Situations` (menu *Create Or
  Reset Situation Test Level*); *Play a situation now* in the Level Debugger. EditMode 521/522, PlayMode 96/96. Played once by the owner, then changed (41): saved credits hurry the next one. Seven waves, about 7 minutes (43): opening, then intense x2, x2, x3 with a release after each. Rejected (owner): a limit on overlapping situations, "one lane
  always open", "neither side empty". Next: fewer stage settings, then situations in the Level Plan window.
  **Known weaknesses, decided by the owner (44); don't raise them again as problems:** Chaser attacks feel alike (new enemy types will fix it); the director has no memory of the story
  (consider it for the **next version of the director**); too hard for slower players (this is a test level; the **real levels** bring the player in gradually, by level design).
- **Front-end UI** (dev log 01, 2026-11-30): the curved main menu is built with UI Toolkit (Home: Play, Controls; Play: Level 1
  = `GameDirector`, Levels 2 and 3 locked). EditMode 222/224 (the two known failures), PlayMode 39/39. Not played by
  hand yet. Not built: the in-game HUD (score, combo, lives "x3"; scoring is undesigned), a way back to the menu from
  a level, the unlock rule (deferred), gamepad menu input (later), the itch.io build (dev log 04). **Player death + game over: dev log 03**, built 2026-12-01, not played by hand;
  EditMode 251/253, PlayMode 47/47. **Scoring and HUD: dev log 02**, built (2026-12-01), works in play (owner checked); EditMode 242/244, PlayMode 44/44 before the
  score-wiring fix (tests not re-run since).
- **Main menu, the tunnel dial: dev log 01** (2026-12-26): built and filmed by script, not played by hand; EditMode 429/430, PlayMode 95/95 after the old ring's
  tests went with it.
  Frame time not measured. Open: the name in Credits (now "mk55a").
- **HUD and game over: dev log 17** (2026-12-26): Heat HUD, shockwave stock, game over along the ring; filmed by script, not played by hand; EditMode 428/429,
  PlayMode 97/97. The owner runs *Add HUD To Open Scene* once in GameDirector. Frame time not measured.
- **Shockwave: dev log 16** (2026-12-25): plasma front with a thick edge, ship always in its centre, opens into the same ( ) everywhere (owner played it before that change).
  EditMode 414/415, PlayMode 94/94.
- **New enemy looks: dev log 13** (2026-12-25): all five in the project, not played by hand; EditMode 380/382, PlayMode 92/92. Frame time not measured
  (about twice as many drawn cube sides per enemy).
- **Chasers: dev logs 14 (keep apart) and 15 (racing drone with a pilot and a lunge)** (2026-12-25): built, filmed by script, not played by hand; EditMode 382/383,
  PlayMode 92/92.
- **New ships: dev log 12** (2026-12-24): Shard and Beetle built and tested in copies, not played by hand; EditMode 371/373, PlayMode 88/88.
  Open: what the slow Beetle gets in return, and choosing a ship in the menu.
- **Boost: dev log 09** (2026-12-23): tank, ramming, shock cone, credit, gauge. Built and tested in copies, not played by
  hand; the owner runs its menu item once.
- **Power-ups: dev log 07** (2026-12-23): twin shots, health, shield. Built and tested in copies, not played by hand;
  EditMode 293/295, PlayMode 74/74. The owner runs the health and shield menu item once.
- **Enemy spawning: dev log 06** (2026-12-22): closer, both sides, materialising. Built and measured by script, not played by
  hand; EditMode 287/289, PlayMode 69/69. The owner runs its menu item once.
- **Arena border and Lancer: dev log 05** (2026-12-22), built, tested in copies, not played by hand; the owner adds each
  with its menu item. The Spitter and Gunner are built too (EditMode 282/284, PlayMode 63/63). Open: beam and shot colours.
- The **Bomber** (sea mine, proximity fuse) is built: `Enemies/Bomber/`, `ProximityFuse` in Core, `FuseLamps`,
  `PulseOnDetonated`, `IFormationMember`. In the sandbox, **B** spawns `FormationTestSpawner`'s Alternate Prefab.
  After it (2026-11-24): EditMode 164/166, PlayMode 24/24.
- Last finished: shockwave reshaped into the expanding ring (o → O → ( )); the tests (`ShockwaveTests`, 17) and
  `PlayerInvulnerabilityTests` have not been run yet. Check the Console and run them first.
- The owner is still applying the shockwave **scene setup**: `Haze` children under both `default` objects, two
  global Volumes (`Shockwave Charge`: vignette 0.45, post exposure -0.7, chromatic aberration 0.35; `Shockwave Release`:
  post exposure +2.5, bloom 4, chromatic aberration 1, lens distortion 0.35; both weight 0, priority 10), and the
  `ShockwaveScreenEffects` component (Main Camera + 2 cues: Charge from Trigger 0→1 at 0.5 s→0 at 0.55 s; Release from
  Release 1 at 0→0 at 0.35 s). Existing `Player_Shockwave` asset still has `FormDistance` 2.5; it should be 4.
- `PC_RPAsset` suggestion not confirmed: Opaque Downsampling 2x Bilinear (cheaper, softer haze).
- The README is behind: it doesn't list the shockwave (Effects still says "in progress"; Controls lacks K), the
  exhaust, the toon shading + outline or the heat haze. Update it only when the owner asks, in their voice.

## 7. Backlog (in rough order)
1. **Formation spawn-in** (built 2026-12-22 for the director, dev log 06; `FormationTestSpawner` still has the old way): a formation's enemies spawn **one at a time, visibly**, each holding its slot
   until the whole formation has spawned (**under 2 s total**), then the formation moves and all members activate
   together. Spawning enemies are harmless and **not registered as targets** until active. A spawn animation comes later as polish.
   Spawning on screen also removes the brute-force hidden-spawn search in `FormationTestSpawner`. Needs a safe distance from the player.
2. **Shared `EnemyPool` service** (`ObjectPool<T>` per prefab, prewarmed to the director's caps per type, registered
   in `GameInstaller`, `IPoolable` spawn/return hooks). Move the Chaser pool out of `FormationTestSpawner`
   (that file is editor/dev-build only, so a release build has no enemy pool today). Pool Drifters too.
3. **Survival director:** budget, enemy cap, cooldowns, rising and falling intensity, a 10-minute run. One spawn-in at a time.
4. **Effects budget:** a scene-wide cap on live debris pieces (thin out per kill when busy), a per-frame pulse cap. Kill bursts are the main frame-time risk.
5. Gunner enemy (multi-hit) + on-enemy hit flash; enemy bullets pooled. (Built 2026-12-22, dev log 05.)
6. Shockwave **charge meter** (replaced 2026-12-26 by the stock earned with kills, dev log 17).
7. Player death explosion (fire-like, with a shockwave ring), off-screen indicators, hit-stop and screen shake, sound. (Death explosion and game over: built 2026-12-01, dev log 03.)
8. Bullet feel: revisit later (option "A voxel slug" was the recommendation; parked by the owner).
9. A playable Windows build locked at 120 FPS (`Application.targetFrameRate = 120` or VSync on a 120 Hz display).
10. **Memory leak check (owner asked to be reminded, 2026-11-29):** install the **Memory Profiler** package (Window >
    Package Manager > Unity Registry > Memory Profiler). Take a snapshot in the menu, play a level, return to the menu,
    take another, then compare the two. Anything that grew and should have been freed is a leak: textures still loaded,
    leaked managed shells (C# objects whose Unity object was destroyed), ever-growing lists. There is no menu scene yet,
    so until there is one: snapshot at the start of `GameDirector`, play and restart the level a few times, snapshot
    again. Do it in a Development Build, like the CPU profiling. Remind the owner when a menu or a full 10-minute run
    exists, or before the Windows build (9).
11. **Tuning pass for fun (owner, 2026-12-22):** readjust the **camera FOV** and the **height the ship can fly**
    (`CylinderConfig` -6..6) together. Until then leave the Chaser's `VerticalLine` max count at 20, although at most 7
    fit today and bigger ones are dropped. When the height changes, recheck: that limit, the border (baked, rerun its
    menu), the Lancer's beam, the Spitter's shot range.

## 8. Known cleanup (rule violations and housekeeping)
- `FormationTestSpawner` creates "Inactive Chaser Pool" and "Formation Occlusion Probe" GameObjects at runtime, and
  `FpsDebugOverlay` creates its own GameObject. Convert them to prefab or scene objects.
- `.idea/` was committed in the first commit; it is now in `.gitignore`. Untrack it if it still shows up.
- `replay_pid*.log` files in the project root are crash logs and can be deleted.
- One EditMode test fails: `CityGenerationTests.RealCityPrefabs_PlanTogetherOnLookTestPlane` (adds a `CityGenerator` to LookTest's plane, which already
  has one, and `[DisallowMultipleComponent]` makes that return null). The test needs updating, not the asset.
- One PlayMode test fails now and then: `ChaserTests.VisualSpin_RotatesOnlyModelAndResetsWhenReused` (each Chaser gets a random pilot, and some steer a little even at speed 0).
- `Shaft_2x2_FinsA.obj` (+ its material) is part of the city kit but no building prefab uses it yet.

## 9. Controls (current)
WASD / up and down arrows move · Space boost (hold; again when empty = credit) · Left mouse / J / left arrow fire left · Right mouse / L / right arrow fire right · K / E / middle mouse shockwave ·
Gamepad: left stick, A boost, LT/RT fire, Y shockwave · Sandbox: F spawn formation, R clear ·
Main menu: Up/Down arrow choose (Left/Right work too), Enter opens, Backspace goes back.

## 10. Scenes
`Assets/Scenes`: **MainMenuScene** (first scene of the build), **LookTest** (current visual and feature test scene), **GameDirector** (survival director work),
**PlayArena**, **LevelTest**.
