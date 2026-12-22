using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    public sealed class SpitterPlayTests
    {
        private const float Radius = 60f;

        private readonly List<Object> _objects = new List<Object>();
        private ContactHazardRegistry _hazards;
        private ShipController _ship;
        private PlayerLife _life;
        private EnemyShotProfile _profile;
        private EnemyShotPool _pool;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var cylinder = Make<CylinderConfig>();
            Set(cylinder, "_radius", Radius);
            _hazards = new ContactHazardRegistry();
            ServiceLocator.Register(cylinder);
            ServiceLocator.Register<ITargetRegistry>(new TargetRegistry());
            ServiceLocator.Register(_hazards);

            var shipObject = Track(new GameObject("Test ship"));
            shipObject.SetActive(false);
            var input = shipObject.AddComponent<LifeTestInput>();
            _ship = shipObject.AddComponent<ShipController>();
            _life = shipObject.AddComponent<PlayerLife>();
            var contact = shipObject.AddComponent<PlayerContact>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(shipObject.transform);
            Set(_ship, "_cylinder", cylinder);
            Set(_ship, "_tuning", Make<ShipTuning>());
            Set(_ship, "_inputSource", input);
            Set(_ship, "_life", _life);
            Set(_life, "_tuning", Make<PlayerLifeTuning>());
            Set(_life, "_ship", _ship);
            Set(_life, "_visual", visual);
            Set(contact, "_ship", _ship);
            Set(contact, "_life", _life);
            Set(contact, "_cylinder", cylinder);
            shipObject.SetActive(true);
            _ship.enabled = false;
            PlacePlayer(100f, 0f);

            var shotPrefab = Track(new GameObject("Shot", typeof(MeshRenderer), typeof(EnemyShot)));
            shotPrefab.SetActive(false);
            _pool = Track(new GameObject("Pool")).AddComponent<EnemyShotPool>();
            Set(_pool, "_prefab", shotPrefab.GetComponent<EnemyShot>());
            Set(_pool, "_prewarm", 4);
            Assert.IsTrue(_pool.Initialize(Radius, _hazards));
            ServiceLocator.Register<IEnemyShotPool>(_pool);
            _profile = Make<EnemyShotProfile>();
            Set(_profile, "_speed", 30f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
                if (_objects[i] != null) Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
            ServiceLocator.Clear();
        }

        [UnityTest]
        public IEnumerator ShowsItsShots_ThenFiresThemAtDifferentAngles_AndTheyFadeOut()
        {
            Spawn(height: -6.05f);                  // the player is 100 m away: it fires anyway
            yield return null;
            yield return null;
            Assert.AreEqual(3, ActiveShots.Length, "They grow at the barrels as the warning.");
            Assert.AreEqual(1, _hazards.Hazards.Count, "Only the body: held shots are harmless.");

            yield return WaitUntilFired();
            Assert.AreEqual(4, _hazards.Hazards.Count);
            yield return new WaitForSeconds(0.1f);
            var shots = ActiveShots;
            Assert.AreEqual(3, shots.Length);
            System.Array.Sort(shots, (a, b) => Along(a).CompareTo(Along(b)));
            Assert.Less(Along(shots[0]), -1f);
            Assert.AreEqual(0f, Along(shots[1]), 0.01f);
            Assert.Greater(Along(shots[2]), 1f);
            foreach (var shot in shots) Assert.Greater(shot.ContactPosition.Height, -5f, "Upwards from the ring.");

            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, ActiveShots.Length, "12 m at 30 m/s: gone.");
            Assert.AreEqual(1, _hazards.Hazards.Count);
        }

        [UnityTest]
        public IEnumerator FiresAgainAndAgain_UntilDestroyed()
        {
            var spitter = Spawn(height: -6.05f, charge: 0.1f, cooldown: 0.1f);
            int volleys = 0;
            bool wasCharging = false;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                if (wasCharging && !spitter.IsArmed) volleys++;
                wasCharging = spitter.IsArmed;
                yield return null;
            }
            Assert.GreaterOrEqual(volleys, 4);
            spitter.TakeHit(1);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(0, ActiveShots.Length, "Nothing new after it died.");
        }

        [UnityTest]
        public IEnumerator Gunner_TurnsToThePlayer_AndFiresABurstAtIt()
        {
            var tuning = Make<GunnerTuning>();
            Set(tuning, "_shot", _profile);
            Set(tuning, "_chargeDuration", 0.1f);
            Set(tuning, "_burstInterval", 0.1f);
            Set(tuning, "_turnSpeed", 2000f);
            Set(tuning, "_cooldown", 20f);
            Set(_profile, "_speed", 5f);
            PlacePlayer(-15f, 0f);                  // screen-right
            var go = Track(new GameObject("Gunner"));
            go.SetActive(false);
            var gunner = go.AddComponent<Gunner>();
            Set(gunner, "_tuning", tuning);
            gunner.PrepareSpawn(_ship, Standing(0f), 0, _ => { });
            go.SetActive(true);
            Assert.AreEqual(0f, gunner.AimDegrees, 0.5f);
            PlacePlayer(15f, 4f);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(180f - Mathf.Atan2(4f, 15f) * Mathf.Rad2Deg, gunner.AimDegrees, 1f, "Followed the player.");
            Assert.Greater(Vector3.Dot(go.transform.forward, CylinderSpace.Tangent(0f)), 0.9f, "The barrel points screen-left.");
            Assert.AreEqual(3, ActiveShots.Length, "A burst of three.");
            foreach (var shot in ActiveShots)
            {
                Assert.Greater(Along(shot), 1f);
                Assert.AreEqual(4f / 15f, shot.ContactPosition.Height / Along(shot), 0.02f, "On the line to the player.");
            }
            gunner.TakeHit(1);
            Assert.IsTrue(gunner.IsAlive, "Two hits.");
            gunner.TakeHit(1);
            Assert.IsFalse(gunner.IsAlive);
        }

        [UnityTest]
        public IEnumerator HangingFromABeacon_FiresDownwards_AndHitsThePlayerOnce()
        {
            var spitter = Spawn(height: 6f, minShots: 1, maxShots: 1);
            Assert.IsTrue(spitter.IsHanging);
            int lives = _life.Lives;
            PlacePlayer(0f, -1f);
            yield return null;
            yield return WaitUntilFired();
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(lives - 1, _life.Lives);
            Assert.AreEqual(0, ActiveShots.Length, "The shot is used up.");
        }

        [UnityTest]
        public IEnumerator DestroyedWhileCharging_ItsShotsGoToo_AndThePoolReusesThem()
        {
            var spitter = Spawn(height: -6.05f, charge: 5f);
            PlacePlayer(15f, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(3, ActiveShots.Length);
            spitter.TakeHit(1);
            Assert.IsFalse(spitter.gameObject.activeSelf);
            Assert.AreEqual(0, ActiveShots.Length);
            Assert.AreEqual(0, _hazards.Hazards.Count);
            for (int i = 0; i < 4; i++) _pool.Get();
            Assert.AreEqual(4, _pool.GetComponentsInChildren<EnemyShot>(true).Length, "All four came back: none was created.");
        }

        private EnemyShot[] ActiveShots => _pool.GetComponentsInChildren<EnemyShot>();
        private static float Along(EnemyShot shot) => CylinderSpace.ShortestDelta(0f, shot.ContactPosition.Angle) * Radius;

        private IEnumerator WaitUntilFired()
        {
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                if (ActiveShots.Length > 0 && ActiveShots[0].IsAlive) yield break;
                yield return null;
            }
            Assert.Fail("It never fired.");
        }

        private Spitter Spawn(float height, int minShots = 3, int maxShots = 3, float charge = 0.15f, float cooldown = 20f)
        {
            var tuning = Make<SpitterTuning>();
            Set(tuning, "_shot", _profile);
            Set(tuning, "_minShots", minShots);
            Set(tuning, "_maxShots", maxShots);
            Set(tuning, "_chargeDuration", charge);
            Set(tuning, "_cooldown", cooldown);
            var go = Track(new GameObject("Spitter"));
            go.SetActive(false);
            var spitter = go.AddComponent<Spitter>();
            Set(spitter, "_tuning", tuning);
            spitter.PrepareSpawn(_ship, Standing(height), 0, _ => { });
            go.SetActive(true);
            return spitter;
        }

        private FormationMotion Standing(float height)
        {
            var formation = Make<FormationDefinition>();
            Set(formation, "_shape", FormationShape.HorizontalLine);
            Set(formation, "_count", 1);
            Set(formation, "_speed", 0f);
            return new FormationMotion(formation, new CylinderPosition(0f, height), Radius, 1);
        }

        private void PlacePlayer(float metres, float height)
        {
            var position = new CylinderPosition(metres / Radius, height);
            Set(_ship, "_previous", position);
            Set(_ship, "_current", position);
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _objects.Add(asset);
            return asset;
        }

        private GameObject Track(GameObject go)
        {
            _objects.Add(go);
            return go;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
