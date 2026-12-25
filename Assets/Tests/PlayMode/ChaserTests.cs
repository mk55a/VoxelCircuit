using System.Collections;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    public sealed class ChaserTestInput : MonoBehaviour, IShipInput
    {
        public Vector2 Move => Vector2.zero;
        public bool ConsumeBoost() => false;
        public bool BoostHeld => false;
    }

    public class ChaserTests
    {
        private GameObject _chaserObject;
        private GameObject _targetObject;
        private GameObject _bulletObject;
        private CylinderConfig _cylinder;
        private ChaserTuning _tuning;
        private ShipTuning _shipTuning;
        private TargetRegistry _registry;
        private ContactHazardRegistry _hazards;
        private Chaser _chaser;
        private ShipController _ship;

        [SetUp]
        public void SetUp()
        {
            _cylinder = ScriptableObject.CreateInstance<CylinderConfig>();
            _tuning = ScriptableObject.CreateInstance<ChaserTuning>();
            _shipTuning = ScriptableObject.CreateInstance<ShipTuning>();
            _registry = new TargetRegistry();
            _hazards = new ContactHazardRegistry();
            ServiceLocator.Register(_cylinder);
            ServiceLocator.Register<ITargetRegistry>(_registry);
            ServiceLocator.Register(_hazards);

            _targetObject = new GameObject("Test target");
            _targetObject.SetActive(false);
            var input = _targetObject.AddComponent<ChaserTestInput>();
            _ship = _targetObject.AddComponent<ShipController>();
            SetField(_ship, "_cylinder", _cylinder);
            SetField(_ship, "_tuning", _shipTuning);
            SetField(_ship, "_inputSource", input);
            SetField(_ship, "_startAngleDegrees", -0.5f * Mathf.Rad2Deg);
            _targetObject.SetActive(true);
            _ship.enabled = false;
            _chaserObject = new GameObject("Test chaser");
            _chaserObject.SetActive(false);
            _chaser = _chaserObject.AddComponent<Chaser>();
            SetField("_tuning", _tuning);
            SetField("_target", _ship);
            _chaserObject.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_chaserObject);
            Object.DestroyImmediate(_targetObject);
            if (_bulletObject != null)
            {
                Object.DestroyImmediate(_bulletObject);
            }
            ServiceLocator.Unregister(_cylinder);
            ServiceLocator.Unregister<ITargetRegistry>(_registry);
            ServiceLocator.Unregister(_hazards);
            Object.DestroyImmediate(_cylinder);
            Object.DestroyImmediate(_tuning);
            Object.DestroyImmediate(_shipTuning);
        }

        [UnityTest]
        public IEnumerator Chaser_PursuesTargetAndResetsWhenReenabled()
        {
            float startDistance = Vector3.Distance(_chaser.Position,
                CylinderSpace.ToWorld(-0.5f, 0f, _cylinder.Radius));
            yield return null;
            yield return null;
            Assert.Less(Vector3.Distance(_chaser.Position,
                CylinderSpace.ToWorld(-0.5f, 0f, _cylinder.Radius)), startDistance);
            Assert.AreEqual(1, _registry.Targets.Count);

            _chaser.TakeHit(1);
            Assert.IsTrue(_chaser.IsAlive);
            _chaser.TakeHit(1);
            Assert.IsFalse(_chaser.IsAlive);
            Assert.IsEmpty(_registry.Targets);
            _chaserObject.SetActive(true);
            Assert.IsTrue(_chaser.IsAlive);
            Assert.AreEqual(1, _registry.Targets.Count);
            _chaser.TakeHit(1);
            Assert.IsTrue(_chaser.IsAlive);
        }

        [UnityTest]
        public IEnumerator Bullet_DamagesAndRemovesChaser()
        {
            _chaser.TakeHit(1);
            _bulletObject = new GameObject("Test bullet");
            var bullet = _bulletObject.AddComponent<Bullet>();
            bool released = false;
            bullet.Initialize(_cylinder.Radius, _registry, _ => released = true);
            bullet.Launch(new CylinderPosition(0f, 0f), Vector2.zero, 1f, 0.4f, 1);
            yield return null;
            yield return null;
            Assert.IsFalse(_chaser.IsAlive);
            Assert.IsTrue(released);
            Assert.IsEmpty(_registry.Targets);
        }

        [UnityTest]
        public IEnumerator Bullet_TurnsToVapourOnTheSkin_AndCanNotHitAgain()
        {
            SetField("_target", _ship);
            _bulletObject = Object.Instantiate(
                UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Bullet.prefab"));
            var bullet = _bulletObject.GetComponent<Bullet>();
            int releases = 0;
            bullet.Initialize(_cylinder.Radius, _registry, _ => releases++);
            int hits = 0;
            float right = _chaser.ContactPosition.Angle + 3f / _cylinder.Radius;    // 3 m to its left on the screen
            bullet.Launch(new CylinderPosition(right, _chaser.ContactPosition.Height), new Vector2(60f, 0f), 0.5f, 0.1f, 1);
            for (float t = 0f; t < 2f && releases == 0; t += Time.deltaTime)
            {
                yield return null;
                if (hits > 0 || Vector3.Distance(bullet.transform.position, _chaser.Position) > _chaser.Radius + 0.15f) continue;
                hits++;
                Assert.AreEqual(0, releases, "it is still turning to vapour");
            }
            Assert.AreEqual(1, hits, "it ended at the enemy's edge");
            Assert.AreEqual(1, releases);
            Assert.IsTrue(_chaser.IsAlive, "one hit of two: the vapour does no damage");
            yield return null;
            Assert.AreEqual(1, releases);
        }

        [UnityTest]
        public IEnumerator ThreeInExactlyTheSamePlace_MoveApart_AndKeepChasing()
        {
            var second = Object.Instantiate(_chaserObject);
            var third = Object.Instantiate(_chaserObject);
            try
            {
                var all = new[] { _chaser, second.GetComponent<Chaser>(), third.GetComponent<Chaser>() };
                float before = CylinderSpace.SurfaceDistance(_chaser.ContactPosition, new CylinderPosition(-0.5f, 0f), _cylinder.Radius);
                yield return new WaitForSeconds(0.6f);
                for (int a = 0; a < 3; a++)
                    for (int b = a + 1; b < 3; b++)
                        Assert.Greater(CylinderSpace.SurfaceDistance(all[a].ContactPosition, all[b].ContactPosition,
                            _cylinder.Radius), 0.6f);
                Assert.Less(CylinderSpace.SurfaceDistance(_chaser.ContactPosition, new CylinderPosition(-0.5f, 0f),
                    _cylinder.Radius), before - 3f, "they still come for the ship");
            }
            finally
            {
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(third);
            }
        }

        [UnityTest]
        public IEnumerator SixChasers_TakeTurnsToLunge()
        {
            SetField(_tuning, "_lungeRest", Vector2.zero);          // all of them want to, all the time
            SetField(_tuning, "_lungeRange", 100f);
            var others = new GameObject[5];
            try
            {
                for (int i = 0; i < others.Length; i++) others[i] = Object.Instantiate(_chaserObject);
                var all = new System.Collections.Generic.List<Chaser> { _chaser };
                foreach (var other in others) all.Add(other.GetComponent<Chaser>());
                int most = 0;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    yield return null;
                    int attacking = 0;
                    foreach (var c in all) if (c.Phase is PilotPhase.Warning or PilotPhase.Lunging) attacking++;
                    most = Mathf.Max(most, attacking);
                }
                Assert.AreEqual(_tuning.LungesAtOnce, most);
            }
            finally
            {
                foreach (var other in others) Object.DestroyImmediate(other);
            }
        }

        [UnityTest]
        public IEnumerator TurningBack_NothingRollsOver()
        {
            _chaserObject.SetActive(false);
            SetField(_chaser, "_startHeadingDegrees", 180f);        // the ship is on the other side
            _chaserObject.SetActive(true);
            Vector3 nose = _chaserObject.transform.forward;
            Vector3 start = _chaserObject.transform.position;
            float firstSide = Mathf.Sign(Vector3.Dot(new Vector3(start.x, 0f, start.z), _chaserObject.transform.right));
            float mostTurned = 1f;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                Vector3 at = _chaserObject.transform.position, outward = new Vector3(at.x, 0f, at.z).normalized;
                float side = Vector3.Dot(outward, _chaserObject.transform.right);
                Assert.Greater(side * firstSide, 0.999f, "the same side stays towards the camera");
                mostTurned = Mathf.Min(mostTurned, Vector3.Dot(nose, _chaserObject.transform.forward));
            }
            Assert.Less(mostTurned, -0.9f, "it did turn back");
        }

        private sealed class FakeDrone : MonoBehaviour, IDroneReadout
        {
            public float Brake { get; set; }
            public float Warning { get; set; }
        }

        [UnityTest]
        public IEnumerator Fins_OpenWhenItBrakes_TrembleBeforeALunge_AndFoldWhenReused()
        {
            var root = new GameObject("Test drone");
            var profile = ScriptableObject.CreateInstance<DroneFinsProfile>();
            try
            {
                root.SetActive(false);
                var model = new GameObject("Model").transform;
                model.SetParent(root.transform, false);
                var fin = new GameObject("Fin").transform;
                fin.SetParent(model, false);
                var folded = Quaternion.Euler(12f, 0f, 0f);
                fin.localRotation = folded;
                var drone = root.AddComponent<FakeDrone>();
                var fins = root.AddComponent<DroneFins>();
                SetField(fins, "_drone", drone);
                SetField(fins, "_model", model);
                SetField(fins, "_fins", new[] { fin });
                SetField(fins, "_profile", profile);
                root.SetActive(true);

                drone.Brake = 1f;
                yield return new WaitForSeconds(0.7f);
                Assert.AreEqual(profile.BrakeAngle, Quaternion.Angle(folded, fin.localRotation), 3f);
                Assert.AreEqual(Vector3.zero, model.localPosition, "braking alone doesn't make it tremble");

                drone.Brake = 0f;
                drone.Warning = 1f;
                float moved = 0f;
                for (int i = 0; i < 10; i++)
                {
                    yield return null;
                    moved = Mathf.Max(moved, model.localPosition.magnitude);
                }
                Assert.Greater(moved, 0.01f);

                root.SetActive(false);
                Assert.Less(Quaternion.Angle(folded, fin.localRotation), 0.1f);
                Assert.AreEqual(Vector3.zero, model.localPosition);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(profile);
            }
        }

        [UnityTest]
        public IEnumerator VisualSpin_RotatesOnlyModelAndResetsWhenReused()
        {
            _chaserObject.SetActive(false);
            var model = new GameObject("Model").transform;
            model.SetParent(_chaserObject.transform, false);
            var baseRotation = Quaternion.Euler(10f, 20f, 30f);
            model.localRotation = baseRotation;
            var spin = _chaserObject.AddComponent<ChaserVisualSpin>();
            SetField(spin, "_model", model);
            SetField(spin, "_degreesPerSecond", 90f);
            SetField(spin, "_speedVariation", 0f);
            SetField(_tuning, "_speed", 0f);
            _chaserObject.SetActive(true);

            Quaternion initialModel = model.localRotation;
            Quaternion initialRoot = _chaserObject.transform.rotation;
            yield return new WaitForSeconds(0.1f);
            Assert.Greater(Quaternion.Angle(initialModel, model.localRotation), 1f);
            Assert.Less(Quaternion.Angle(initialRoot, _chaserObject.transform.rotation), 0.01f);
            Assert.AreEqual(1, _hazards.Hazards.Count);

            _chaserObject.SetActive(false);
            Assert.Less(Quaternion.Angle(baseRotation, model.localRotation), 0.01f);
            SetField(spin, "_degreesPerSecond", 0f);
            _chaserObject.SetActive(true);
            yield return null;
            Assert.Less(Quaternion.Angle(baseRotation, model.localRotation), 0.01f);
        }

        [UnityTest]
        public IEnumerator Chaser_AtUpperEdgeContinuesWithoutBouncing()
        {
            return CheckEdgeWithoutBounce(1f);
        }

        [UnityTest]
        public IEnumerator Chaser_AtLowerEdgeContinuesWithoutBouncing()
        {
            return CheckEdgeWithoutBounce(-1f);
        }

        private IEnumerator CheckEdgeWithoutBounce(float direction)
        {
            _chaserObject.SetActive(false);
            float edge = direction > 0f ? _cylinder.MaxHeight : _cylinder.MinHeight;
            SetField("_startHeight", edge);
            SetField("_startHeadingDegrees", direction * 90f);
            var position = new CylinderPosition(-0.5f, edge);
            SetField(_ship, "_previous", position);
            SetField(_ship, "_current", position);
            _chaserObject.SetActive(true);

            var previousDirection = _chaser.transform.forward;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
                Assert.LessOrEqual(_chaser.Position.y, _cylinder.MaxHeight);
                Assert.GreaterOrEqual(_chaser.Position.y, _cylinder.MinHeight);
                float turn = Vector3.Angle(previousDirection, _chaser.transform.forward);
                Assert.Less(turn, 20f, "Chaser visually reversed at the boundary.");
                previousDirection = _chaser.transform.forward;
            }
        }

        private void SetField(string name, object value)
        {
            SetField(_chaser, name, value);
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }
    }
}
