using UnityEditor;

namespace CylinderShooter.Editor
{
    /// <summary>
    /// Every asset path the editor tools and tests load or create, in one place. When a folder moves, only this
    /// file changes. Layout: materials in <c>Materials/</c>, tunable ScriptableObjects in <c>Tuning/</c>, prefabs in
    /// <c>Prefabs/</c>, raw art (meshes, textures, shaders) in <c>Art/</c>.
    /// </summary>
    public static class ProjectPaths
    {
        public const string TuningFolder = "Assets/Tuning";
        public const string PlayerTuningFolder = TuningFolder + "/Player";
        public const string FormationsFolder = TuningFolder + "/Formations";
        public const string DirectorFolder = TuningFolder + "/Director";
        public const string SpawnTestFolder = DirectorFolder + "/SpawnTest";
        public const string GunnerEnemy = SpawnTestFolder + "/Enemy_Gunner.asset";
        public const string SpitterEnemy = SpawnTestFolder + "/Enemy_Spitter.asset";
        public const string LancerEnemy = SpawnTestFolder + "/Enemy_Lancer.asset";
        public const string LevelDebuggerStyle = "Assets/Scripts/Editor/Levels/LevelDebugger.uss";

        public const string CylinderConfig = TuningFolder + "/World/CylinderConfig.asset";
        public const string ShipTuning = PlayerTuningFolder + "/ShipTuning.asset";
        public const string WeaponTuning = PlayerTuningFolder + "/WeaponTuning.asset";
        public const string PlayerLifeTuning = PlayerTuningFolder + "/PlayerLifeTuning.asset";

        public const string MaterialsFolder = "Assets/Materials";
        public const string CombatMaterialsFolder = MaterialsFolder + "/Combat";
        public const string ArenaMaterialsFolder = MaterialsFolder + "/Arena";
        public const string EnvironmentMaterialsFolder = MaterialsFolder + "/Environment";

        public const string PrefabsFolder = "Assets/Prefabs";
        public const string CombatPrefabsFolder = PrefabsFolder + "/Combat";
        public const string ChaserPrefab = PrefabsFolder + "/Enemies/Chaser.prefab";
        public const string DrifterPrefab = PrefabsFolder + "/Enemies/Drifter.prefab";
        public const string BomberPrefab = PrefabsFolder + "/Enemies/Bomber.prefab";
        public const string GunnerPrefab = PrefabsFolder + "/Enemies/Gunner.prefab";
        public const string SpitterPrefab = PrefabsFolder + "/Enemies/Spitter.prefab";
        public const string EnemyShotPrefab = CombatPrefabsFolder + "/EnemyShot.prefab";
        public const string LancerPrefab = PrefabsFolder + "/Enemies/Lancer.prefab";

        public const string ArenaArtFolder = "Assets/Art/Arena";
        public const string EnvironmentArtFolder = "Assets/Art/Environment";
        public const string CityPrefabsFolder = "Assets/Art/City/Prefabs";

        public const string LevelTestScene = "Assets/Scenes/LevelTest.unity";
        public const string LookTestScene = "Assets/Scenes/LookTest.unity";
        public const string PlayArenaScene = "Assets/Scenes/PlayArena.unity";
        public const string MainMenuScene = "Assets/Scenes/MainMenuScene.unity";
        public const string GameDirectorScene = "Assets/Scenes/GameDirector.unity";

        public const string UiTuningFolder = TuningFolder + "/UI";
        public const string UiMaterialsFolder = MaterialsFolder + "/UI";
        public const string UiFolder = "Assets/UI";                       // UI Toolkit: UXML, USS, PanelSettings, theme
        public const string UiTheme = UiFolder + "/UnityDefaultRuntimeTheme.tss";
        public const string MenuUiFolder = UiFolder + "/Menu";
        public const string ScreenPanel = UiFolder + "/Screen_Panel.asset";
        public const string SkyMaterial = EnvironmentMaterialsFolder + "/Sky_LowCloud.mat";
        public const string ScoreProfile = TuningFolder + "/Scoring/ScoreProfile.asset";
<<<<<<< HEAD
        public const string MenuHelixProfile = UiTuningFolder + "/MenuHelixProfile.asset";
        public const string MenuHelixMesh = "Assets/Art/Menu/Menu_Helix.asset";
        public const string MenuHelixMaterial = UiMaterialsFolder + "/Menu_Helix.mat";
        public const string MenuGlowMaterial = UiMaterialsFolder + "/Menu_Glow.mat";
=======
        public const string DialMenuProfile = UiTuningFolder + "/DialMenuProfile.asset";
        public const string DialMenuUxml = MenuUiFolder + "/DialMenu.uxml";
        public const string MenuTunnelMesh = "Assets/Art/Menu/Menu_Tunnel.asset";
        public const string MenuTunnelMaterial = UiMaterialsFolder + "/Menu_Tunnel.mat";
        public const string MenuBackdropMaterial = UiMaterialsFolder + "/Menu_Backdrop.mat";
        public const string MenuEngineGlowMaterial = UiMaterialsFolder + "/Menu_Engine_Glow.mat";
        public const string ShipSpawnInMaterial = MaterialsFolder + "/VFX/Ship_Spawn_In.mat";
        public const string ShipDesignsFolder = PlayerTuningFolder + "/Ships";
        public const string ShipRoster = ShipDesignsFolder + "/ShipRoster.asset";
>>>>>>> juice
        public const string HudProfile = UiTuningFolder + "/HudProfile.asset";
        public const string HudUxml = UiFolder + "/Hud/Hud.uxml";
        public const string HudPrefab = PrefabsFolder + "/UI/Hud.prefab";
        public const string GameOverUxml = UiFolder + "/GameOver/GameOver.uxml";
        public const string GameOverPrefab = PrefabsFolder + "/UI/GameOver.prefab";
        public const string GameOverProfile = UiTuningFolder + "/GameOverProfile.asset";
        public const string ShockwaveSupply = PlayerTuningFolder + "/ShockwaveSupply.asset";
        public const string DeathProfile = PlayerTuningFolder + "/DeathProfile.asset";
        public const string DeathBlastMaterial = MaterialsFolder + "/VFX/Death_Blast.mat";
        public const string PlayerDeathPrefab = PrefabsFolder + "/Player/PlayerDeath.prefab";

        public const string ArenaBorderProfile = TuningFolder + "/World/ArenaBorderProfile.asset";
        public const string ArenaBorderMaterial = ArenaMaterialsFolder + "/Arena_Border.mat";
        public const string BorderFieldMaterial = ArenaMaterialsFolder + "/Border_Field.mat";
        public const string ArenaRingMeshes = ArenaArtFolder + "/Arena_Ring.asset";
        public const string BeaconModel = ArenaArtFolder + "/Beacon.obj";
        public const string ArenaBorderPrefab = PrefabsFolder + "/Arena/ArenaBorder.prefab";

        /// <summary>Creates a folder and any missing parents, e.g. "Assets/Tuning/Player".</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        /// <summary>The folder part of an asset path ("Assets/A/b.asset" gives "Assets/A").</summary>
        public static string FolderOf(string assetPath) => assetPath.Substring(0, assetPath.LastIndexOf('/'));
    }
}
