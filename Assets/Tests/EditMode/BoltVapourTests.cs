using CylinderShooter.Combat;
using CylinderShooter.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CylinderShooter.Tests
{
    public sealed class BoltVapourTests
    {
        private sealed class Settings : IBoltVapourSettings
        {
            public float TrailSeconds { get; set; } = 0.1f;
            public float VaporiseSeconds { get; set; } = 0.3f;
        }

        [Test]
        public void Trail_StartsAtTheMuzzle_AndStopsGrowing()
        {
            var bolt = new BoltVapour(new Settings());
            bolt.Launch(60f);
            Assert.AreEqual(0f, bolt.TrailLength);
            bolt.Tick(0.05f);
            Assert.AreEqual(3f, bolt.TrailLength, 1e-4f, "no gas behind the muzzle");
            bolt.Tick(0.2f);
            Assert.AreEqual(6f, bolt.TrailLength, 1e-4f, "older gas is gone");
            Assert.AreEqual(15f, bolt.Flown, 1e-4f);
        }

        [Test]
        public void Vaporising_StopsTheBolt_AndEnds_ThenItCanFlyAgain()
        {
            var bolt = new BoltVapour(new Settings());
            bolt.Launch(60f);
            bolt.Tick(0.1f);
            Assert.AreEqual(0f, bolt.Vaporised);
            bolt.Vaporise();
            bolt.Tick(0.15f);
            Assert.AreEqual(6f, bolt.Flown, 1e-4f, "it stays where it ended");
            Assert.AreEqual(0.5f, bolt.Vaporised, 1e-4f);
            Assert.IsFalse(bolt.IsGone);
            bolt.Tick(0.2f);
            Assert.AreEqual(1f, bolt.Vaporised);
            Assert.IsTrue(bolt.IsGone);
            bolt.Launch(80f);
            Assert.IsFalse(bolt.IsGone);
            Assert.AreEqual(0f, bolt.TrailLength);
        }

        [Test]
        public void TheTrail_IsNeverCutOffByAShortEnd()
        {
            var bolt = new BoltVapour(new Settings { VaporiseSeconds = 0.02f });
            bolt.Launch(60f);
            bolt.Vaporise();
            bolt.Tick(0.05f);
            Assert.IsFalse(bolt.IsGone, "gas from the last metre lasts 0.1 s");
            bolt.Tick(0.06f);
            Assert.IsTrue(bolt.IsGone);
        }

        [Test]
        public void Prefab_IsSetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Bullet.prefab");
            var look = new SerializedObject(prefab.GetComponent<Bullet>()).FindProperty("_look").objectReferenceValue;
            Assert.IsInstanceOf<BoltVapourRenderer>(look);
            var so = new SerializedObject(look);
            Assert.IsNotNull(so.FindProperty("_profile").objectReferenceValue);
            var renderer = (MeshRenderer)so.FindProperty("_renderer").objectReferenceValue;
            Assert.AreEqual("VoxelCircuit/Bolt", renderer.sharedMaterial.shader.name);
            Assert.IsNotNull(renderer.GetComponent<MeshFilter>().sharedMesh);
        }
    }
}
