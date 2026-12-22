using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Editor;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using CylinderShooter.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class SpitterTests
    {
        private const string RunMenu = "Run Cylinder Shooter > Enemies > Build Spitter And Add To Open Scene.";

        private sealed class Settings : IVolleySettings
        {
            public float TriggerRange => 20f;
            public float FuseDuration => 0.5f;
            public float BlinkRateStart => 5f;
            public float BlinkRateEnd => 10f;
            public float Cooldown => 1f;
            public int BurstCount { get; set; } = 1;
            public float BurstInterval => 0.2f;
        }

        [Test]
        public void Volley_WarnsFiresRests_AndStartsAgain()
        {
            var volley = new VolleyCycle(new Settings());
            Assert.AreEqual(VolleyStep.None, volley.Tick(0.1f, 21f, true), "Out of range.");
            Assert.AreEqual(VolleyStep.ChargeStarted, volley.Tick(0.1f, 10f, true));
            Assert.IsTrue(volley.IsCharging);
            Assert.AreEqual(VolleyStep.None, volley.Tick(0.3f, 100f, true), "A started warning isn't cancelled.");
            Assert.AreEqual(0.8f, volley.ChargeProgress, 1e-3f);
            Assert.AreEqual(VolleyStep.Fired, volley.Tick(0.2f, 100f, false));
            Assert.IsFalse(volley.IsCharging);
            Assert.AreEqual(VolleyStep.None, volley.Tick(0.9f, 10f, true), "Resting.");
            Assert.AreEqual(VolleyStep.None, volley.Tick(0.2f, 10f, true));
            Assert.AreEqual(VolleyStep.ChargeStarted, volley.Tick(0.1f, 10f, true));
        }

        [Test]
        public void Burst_FiresSeveralTimesAfterOneWarning_ThenRests()
        {
            var volley = new VolleyCycle(new Settings { BurstCount = 3 });
            var fired = new System.Collections.Generic.List<int>();
            for (int i = 1; i <= 40; i++)
                if (volley.Tick(0.05f, 0f, true) == VolleyStep.Fired) fired.Add(i);
            // Warning 0.5 s, shots 0.2 s apart; the next warning ends 1.5 s after the last shot, beyond these 2 s.
            Assert.AreEqual(3, fired.Count);
            Assert.AreEqual(10, fired[0], 1);
            Assert.AreEqual(4, fired[1] - fired[0], 1);
            Assert.AreEqual(4, fired[2] - fired[1], 1);
        }

        [Test]
        public void Aim_IsInScreenDirections_AlsoAcrossTheSeam()
        {
            var from = new CylinderPosition(0.02f, 0f);
            Assert.AreEqual(0f, AimMath.DegreesTowards(from, new CylinderPosition(-0.1f, 0f), 60f), 1e-2f, "Screen-right.");
            Assert.AreEqual(180f, Mathf.Abs(AimMath.DegreesTowards(from, new CylinderPosition(0.1f, 0f), 60f)), 1e-2f);
            Assert.AreEqual(90f, AimMath.DegreesTowards(from, new CylinderPosition(0.02f, 5f), 60f), 1e-2f);
            var target = new CylinderPosition(-0.2f, 4f);
            float metres = new Vector2(0.22f * 60f, 4f).magnitude;
            var reached = AimMath.Ahead(from, AimMath.Direction(AimMath.DegreesTowards(from, target, 60f)), metres, 60f);
            Assert.AreEqual(0f, CylinderSpace.ShortestDelta(target.Angle, reached.Angle), 1e-3f);
            Assert.AreEqual(4f, reached.Height, 1e-3f);
        }

        [TestCase(1, "010")]
        [TestCase(2, "101")]
        [TestCase(3, "111")]
        public void Pattern_IsAlwaysSymmetrical(int shots, string expected)
        {
            string fired = "";
            for (int i = 0; i < VolleyPattern.Barrels; i++) fired += VolleyPattern.Fires(i, shots) ? "1" : "0";
            Assert.AreEqual(expected, fired);
        }

        private sealed class Body : IContactHazard
        {
            public bool IsAlive => true;
            public float Radius => 1f;
            public CylinderPosition PreviousContactPosition => default;
            public CylinderPosition ContactPosition => default;
            public void DestroyOnContact() { }
        }

        private sealed class Shot : IProjectileHazard
        {
            public bool IsAlive => true;
            public float Radius => 1f;
            public CylinderPosition PreviousContactPosition => default;
            public CylinderPosition ContactPosition => default;
            public void DestroyOnContact() { }
        }

        [Test]
        public void ShotsInTheAir_DontCountAsEnemiesAlive()
        {
            var hazards = new ContactHazardRegistry();
            hazards.Register(new Body());
            hazards.Register(new Shot());
            Assert.AreEqual(1, new HazardBattlefield(hazards).AliveEnemies);
        }

        [Test]
        public void GunnerPrefab_IsFullyWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.GunnerPrefab);
            if (prefab == null) Assert.Ignore("Run Cylinder Shooter > Enemies > Build Gunner And Add To Open Scene.");
            var gunner = prefab.GetComponent<Gunner>();
            Assert.IsTrue(gunner.HasValidTuning);
            Assert.AreSame(gunner, prefab.GetComponents<MonoBehaviour>()[0], "Gunner must be the first script.");
            Assert.IsNotNull(prefab.GetComponent<ShatterOnDestroyed>());
            Assert.IsNotNull(prefab.GetComponent<HitFlash>());
            var model = prefab.GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual("VoxelCircuit/Gameplay Toon", model.sharedMaterial.shader.name);
            Assert.AreEqual(1.15f, model.bounds.extents.z, 0.01f, "The barrel tip GunnerTuning expects.");
        }

        [Test]
        public void Prefab_IsFullyWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.SpitterPrefab);
            if (prefab == null) Assert.Ignore(RunMenu);
            var spitter = prefab.GetComponent<Spitter>();
            Assert.IsTrue(spitter.HasValidTuning);
            Assert.AreSame(spitter, prefab.GetComponents<MonoBehaviour>()[0], "Spitter must be the first script.");
            Assert.IsNotNull(prefab.GetComponent<ShatterOnDestroyed>());
            Assert.IsNotNull(prefab.GetComponent<PulseOnDestroyed>());
            Assert.IsNotNull(prefab.GetComponent<FuseLamps>());
            var model = prefab.GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual("VoxelCircuit/Gameplay Toon", model.sharedMaterial.shader.name);
            Assert.AreEqual(LayerMask.NameToLayer("Gameplay"), model.gameObject.layer);
            Assert.AreEqual(spitter.HeightAboveDeck, model.bounds.extents.y, 0.01f);
            var shot = AssetDatabase.LoadAssetAtPath<EnemyShot>(ProjectPaths.EnemyShotPrefab);
            Assert.AreEqual("VoxelCircuit/Enemy Shot", shot.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
        }
    }
}
