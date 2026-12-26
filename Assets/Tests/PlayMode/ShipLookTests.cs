using System.Collections;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    /// <summary>The real ship prefab with each design on it.</summary>
    public sealed class ShipLookTests
    {
        private GameObject _holder;

        [TearDown]
        public void TearDown()
        {
            if (_holder != null) Object.Destroy(_holder);
        }

        [UnityTest]
        public IEnumerator Ship_FliesAndLooksLikeItsDesign([Values("Shard", "Beetle", "Kestrel")] string name)
        {
            var design = AssetDatabase.LoadAssetAtPath<ShipDesign>($"Assets/Tuning/Player/Ships/Ship_{name}.asset");
            _holder = new GameObject("Holder");
            _holder.SetActive(false);       // so that the design is there before the ship wakes up
            var ship = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Ship.prefab"),
                _holder.transform);
            Set(ship.GetComponent<ShipLook>(), "_design", design);
            // These need the services of a whole level, which have nothing to do with the look.
            Object.DestroyImmediate(ship.GetComponent<MainCannon>());
            Object.DestroyImmediate(ship.GetComponent<PlayerContact>());
            _holder.SetActive(true);
            yield return null;

            Assert.AreSame(design.Tuning, ship.GetComponent<ShipController>().Tuning);
            Assert.AreEqual(design.Tuning.MaxSpeed, ship.GetComponent<ShipController>().CruiseSpeed);
            var filter = (MeshFilter)Get(ship.GetComponent<ShipLook>(), "_model");
            Assert.AreSame(design.Model, filter.sharedMesh);
            Assert.AreSame(design.Material, filter.GetComponent<MeshRenderer>().sharedMaterial);
            var shape = (VoxelShape)Get(ship.GetComponent<ShatterOnDestroyed>(), "_shape");
            Assert.AreEqual(VoxelShape.Parse(design.Voxels.text).Count, shape.Count);
            Assert.AreEqual(design.Nozzle, ship.GetComponentInChildren<ThrusterExhaust>().transform.localPosition);
        }

        [UnityTest]
        public IEnumerator Beetle_HasItsOwnEngineAndTheOthersKeepThePrefabs([Values("Shard", "Beetle")] string name)
        {
            var design = AssetDatabase.LoadAssetAtPath<ShipDesign>($"Assets/Tuning/Player/Ships/Ship_{name}.asset");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Ship.prefab");
            _holder = new GameObject("Holder");
            _holder.SetActive(false);
            var ship = Object.Instantiate(prefab, _holder.transform);
            Set(ship.GetComponent<ShipLook>(), "_design", design);
            Object.DestroyImmediate(ship.GetComponent<MainCannon>());
            Object.DestroyImmediate(ship.GetComponent<PlayerContact>());
            _holder.SetActive(true);
            yield return null;

            var flame = (Renderer)Get(ship.GetComponentInChildren<ThrusterExhaust>(), "_flameRenderer");
            var usual = (Renderer)Get(prefab.GetComponentInChildren<ThrusterExhaust>(), "_flameRenderer");
            var vapour = (Renderer)Get(ship.GetComponent<ShipLook>(), "_engineVapour");
            if (name == "Beetle")
            {
                Assert.AreSame(design.Exhaust.Flame, flame.sharedMaterial);
                Assert.AreEqual("VoxelCircuit/Heavy Exhaust", flame.sharedMaterial.shader.name);
                Assert.AreSame(design.EngineVapour, vapour.sharedMaterial);
            }
            else Assert.AreSame(usual.sharedMaterial, flame.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator Bullet_WearsTheLookOfTheGunThatFiredIt_AndGivesItBack()
        {
            var green = AssetDatabase.LoadAssetAtPath<ShipDesign>("Assets/Tuning/Player/Ships/Ship_Beetle.asset").Bullets;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Bullet.prefab");
            _holder = Object.Instantiate(prefab);
            var bullet = _holder.GetComponent<Bullet>();
            bullet.Initialize(60f, new TargetRegistry(), _ => { });
            var bolt = _holder.GetComponentInChildren<MeshRenderer>();
            var usual = bolt.sharedMaterial;

            bullet.Launch(new CylinderPosition(0f, 0f), new Vector2(60f, 0f), 1f, 0.4f, 1, green);
            yield return null;
            Assert.AreSame(green.Material, bolt.sharedMaterial);
            Assert.AreNotSame(usual, bolt.sharedMaterial);

            bullet.Launch(new CylinderPosition(0f, 0f), new Vector2(60f, 0f), 1f, 0.4f, 1);
            Assert.AreSame(usual, bolt.sharedMaterial, "a pooled bullet must not stay green for the next gun");
        }

        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        private static object Get(object target, string name) => Field(target, name).GetValue(target);
        private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
    }
}
