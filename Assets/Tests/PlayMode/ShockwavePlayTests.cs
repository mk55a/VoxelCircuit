using System.Collections;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    /// <summary>The real shockwave prefab with its real materials.</summary>
    public sealed class ShockwavePlayTests
    {
        private GameObject _wave;
        private CylinderConfig _cylinder;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            _cylinder = AssetDatabase.LoadAssetAtPath<CylinderConfig>("Assets/Tuning/World/CylinderConfig.asset");
            ServiceLocator.Register(_cylinder);
            ServiceLocator.Register<ITargetRegistry>(new TargetRegistry());
            _wave = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Shockwave.prefab"));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_wave);
            ServiceLocator.Clear();
        }

        [UnityTest]
        public IEnumerator GasBehindTheFront_IsStillDrawn_WhenTheFrontHasLeftTheScreen()
        {
            var emitter = _wave.GetComponent<ShockwaveEmitter>();
            Assert.IsTrue(emitter.TryTrigger(new CylinderPosition(0f, 0f)));
            yield return new WaitForSeconds(0.6f);

            foreach (var renderer in _wave.GetComponentsInChildren<Renderer>())
            {
                Assert.IsTrue(renderer.enabled, renderer.name);
                // The object sits at the front; its gas lies behind it, back towards where the wave started (angle 0).
                Vector3 front = renderer.transform.position;
                float angle = Mathf.Atan2(front.x, front.z);
                float gasAngle = angle - Mathf.Sign(angle) * 6f / _cylinder.Radius;
                Vector3 gas = CylinderSpace.ToWorld(gasAngle, front.y, new Vector2(front.x, front.z).magnitude);
                Assert.IsTrue(renderer.bounds.Contains(gas), $"{renderer.name}: Unity would skip the gas 6 m behind the front");
            }
        }

        [Test]
        public void Materials_HaveEveryValueTheEmitterSets()
        {
            string[] names =
            {
                "_Fade", "_CurveDepth", "_FrontDistance", "_TrailLength", "_ClipBottom", "_ClipTop", "_ReachUp", "_ReachDown",
                "_SurfaceRadius", "_Margin", "_Side"
            };
            foreach (var renderer in _wave.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsTrue(renderer.sharedMaterial.shader.isSupported, renderer.sharedMaterial.name);
                foreach (string name in names)
                    Assert.IsTrue(renderer.sharedMaterial.HasProperty(name), $"{renderer.sharedMaterial.name} has no {name}");
            }
        }
    }
}
