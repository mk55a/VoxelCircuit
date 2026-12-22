using CylinderShooter.Core;
using CylinderShooter.Editor;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class LancerTests
    {
        private const float Radius = 60f;

        private sealed class Settings : IBeamSettings
        {
            public float TriggerRange => 30f;
            public float FuseDuration => 1f;
            public float BlinkRateStart => 5f;
            public float BlinkRateEnd => 16f;
            public float GrowDuration => 0.2f;
        }

        [Test]
        public void Beam_WaitsForThePlayer_WarnsThenFires_AndNeverStops()
        {
            var beam = new ChargedBeam(new Settings());
            beam.Tick(5f, 31f, true);
            Assert.AreEqual(BeamState.Idle, beam.State, "The player is out of range.");
            beam.Tick(5f, 10f, false);
            Assert.AreEqual(BeamState.Idle, beam.State, "The player is respawning.");

            beam.Tick(0.5f, 10f, true);
            Assert.AreEqual(BeamState.Charging, beam.State);
            Assert.AreEqual(0f, beam.Extension);
            beam.Tick(0.6f, 200f, true);
            Assert.AreEqual(BeamState.Firing, beam.State, "Leaving doesn't cancel the warning.");
            beam.Tick(0.1f, 200f, true);
            Assert.AreEqual(0.5f, beam.Extension, 1e-4f);
            beam.Tick(100f, 200f, false);
            Assert.AreEqual(BeamState.Firing, beam.State);
            Assert.AreEqual(1f, beam.Extension);
            Assert.AreEqual(1f, beam.BlinkLevel, "The lamps stay lit while it fires.");

            beam.Reset();
            Assert.AreEqual(BeamState.Idle, beam.State);
            Assert.AreEqual(0f, beam.Extension);
        }

        private static CylinderPosition At(float metres, float height) => new CylinderPosition(metres / Radius, height);

        private static bool Touches(CylinderPosition from, CylinderPosition to, float beamAt = 0f) =>
            CylinderContact.SweptSphereBeam(from, to, 0.8f, At(beamAt, -5.7f), 12.6f, 0.25f, Radius);

        [Test]
        public void Beam_CatchesAShipThatCrossesInOneFrame()
        {
            Assert.IsTrue(Touches(At(-5f, 2f), At(5f, 3f)));
            Assert.IsTrue(Touches(At(5f, 2f), At(-5f, 3f)));
        }

        [Test]
        public void Beam_TouchesOnlyWithinItsWidth()
        {
            Assert.IsTrue(Touches(At(1f, 0f), At(1f, 0f)), "0.8 + 0.25 m reaches 1.05 m.");
            Assert.IsFalse(Touches(At(1.1f, 0f), At(1.1f, 0f)));
            Assert.IsFalse(Touches(At(1.1f, -5f), At(1.1f, 5f)));
        }

        [Test]
        public void Beam_IsOnlyDeadlyBetweenItsEnds()
        {
            Assert.IsFalse(CylinderContact.SweptSphereBeam(At(-5f, 3f), At(5f, 3f), 0.8f, At(0f, -5.7f), 2f, 0.25f, Radius),
                "Still growing: it hasn't reached the ship's height.");
            Assert.IsTrue(CylinderContact.SweptSphereBeam(At(-5f, -3f), At(5f, -3f), 0.8f, At(0f, -5.7f), 2f, 0.25f, Radius),
                "The ship's lower edge clips the tip.");
        }

        [Test]
        public void Beam_WorksAcrossTheSeam()
        {
            Assert.IsTrue(CylinderContact.SweptSphereBeam(At(-3f, 0f), At(3f, 0f), 0.8f, At(0f, -5.7f), 12.6f, 0.25f, Radius));
            Assert.IsFalse(Touches(At(180f, 0f), At(186f, 0f)), "The far side of the ring.");
        }

        [Test]
        public void Prefab_IsFullyWired()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectPaths.LancerPrefab);
            if (prefab == null)
                Assert.Ignore("Run Cylinder Shooter > Enemies > Build Lancer And Add To Spawn Test Level.");
            var lancer = prefab.GetComponent<Lancer>();
            Assert.IsTrue(lancer.HasValidTuning);
            Assert.AreSame(lancer, prefab.GetComponents<MonoBehaviour>()[0], "Lancer must be the first script.");
            Assert.IsNotNull(prefab.GetComponent<ShatterOnDestroyed>());
            Assert.IsNotNull(prefab.GetComponent<PulseOnDestroyed>());
            Assert.IsNotNull(prefab.GetComponent<FuseLamps>());
            Assert.IsNotNull(prefab.GetComponent<HitFlash>());
            var beam = prefab.GetComponentInChildren<BeamEffect>(true);
            Assert.IsNotNull(beam);
            Assert.AreEqual("VoxelCircuit/Beam", beam.GetComponent<MeshRenderer>().sharedMaterial.shader.name);
            Assert.IsNotNull(beam.GetComponent<MeshFilter>().sharedMesh);
            Assert.AreNotEqual(LayerMask.NameToLayer("Gameplay"), beam.gameObject.layer, "Light gets no outline.");
            var model = prefab.transform.Find("Lancer").GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual("VoxelCircuit/Gameplay Toon", model.sharedMaterial.shader.name);
            Assert.AreEqual(LayerMask.NameToLayer("Gameplay"), model.gameObject.layer);
            Assert.AreEqual(1.05f, model.bounds.extents.y, 0.01f, "Height Above Deck is half the model's height.");
        }

        [Test]
        public void EnemyAsset_ArrivesOutsideItsWakeRange()
        {
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(ProjectPaths.LancerEnemy);
            if (enemy == null)
                Assert.Ignore("Run Cylinder Shooter > Enemies > Build Lancer And Add To Spawn Test Level.");
            Assert.IsNotNull(enemy.Prefab);
            Assert.AreEqual(1, enemy.Entries.Count);
            Assert.AreEqual(EntryStyle.AtDistance, enemy.Entries[0].Style);
            Assert.Greater(enemy.Entries[0].Distance, 30f);
        }
    }
}
