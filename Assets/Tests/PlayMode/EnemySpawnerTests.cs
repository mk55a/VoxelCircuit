using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Cam;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using CylinderShooter.Levels;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    public sealed class EnemySpawnerTests
    {
        private sealed class AllowAll : ISpawnApproval
        {
            public SpawnVerdict Verdict = SpawnVerdict.Approved;
            public SpawnVerdict Approve(IEnemyType type, int count) => Verdict;
        }

        private readonly List<Object> _objects = new List<Object>();
        private EnemyPool _pool;
        private EnemySpawner _spawner;
        private EnemyDefinition _enemy;
        private EnemyFormationOption _line;
        private ShipController _ship;
        private GameObject _camera;

        [SetUp]
        public void SetUp()
        {
            var cylinder = Make<CylinderConfig>();
            Set(cylinder, "_radius", 60f);
            ServiceLocator.Register(cylinder);
            ServiceLocator.Register<ITargetRegistry>(new TargetRegistry());
            ServiceLocator.Register(new ContactHazardRegistry());

            var shipObject = Track(new GameObject("Ship"));
            shipObject.SetActive(false);
            var input = shipObject.AddComponent<LifeTestInput>();
            var ship = shipObject.AddComponent<ShipController>();
            Set(ship, "_cylinder", cylinder);
            Set(ship, "_tuning", Make<ShipTuning>());
            Set(ship, "_inputSource", input);
            shipObject.SetActive(true);
            ship.enabled = false;
            _ship = ship;

            _camera = Track(new GameObject("Camera"));
            var camera = _camera.AddComponent<Camera>();
            camera.transform.position = new Vector3(0f, 0f, 82f);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            camera.aspect = 16f / 9f;
            camera.fieldOfView = 44f;

            var prefabObject = Track(new GameObject("Chaser prefab"));
            prefabObject.SetActive(false);
            var prefab = prefabObject.AddComponent<Chaser>();
            Set(prefab, "_tuning", Make<ChaserTuning>());

            var formation = Make<FormationDefinition>();
            Set(formation, "_shape", FormationShape.HorizontalLine);
            Set(formation, "_count", 3);
            Set(formation, "_detectionRange", 0f);
            _enemy = Make<EnemyDefinition>();
            Set(_enemy, "_prefab", prefab);
            Set(_enemy, "_prewarm", 2);
            _line = new EnemyFormationOption(formation, 3, 3);
            ((List<EnemyFormationOption>)Get(_enemy, "_formations")).Add(_line);

            var poolObject = Track(new GameObject("Pool"));
            var inactive = new GameObject("Inactive");
            inactive.transform.SetParent(poolObject.transform);
            inactive.SetActive(false);
            var active = new GameObject("Active");
            active.transform.SetParent(poolObject.transform);
            _pool = poolObject.AddComponent<EnemyPool>();
            Set(_pool, "_inactiveRoot", inactive.transform);
            Set(_pool, "_activeRoot", active.transform);

            var spawnerObject = Track(new GameObject("Spawner"));
            spawnerObject.SetActive(false);
            _spawner = spawnerObject.AddComponent<EnemySpawner>();
            Set(_spawner, "_ship", ship);
            Set(_spawner, "_camera", camera);
            Set(_spawner, "_pool", _pool);
            Set(_spawner, "_placement", Make<SpawnPlacementProfile>());
            spawnerObject.SetActive(true);
            Assert.IsTrue(_pool.Initialize(new[] { _enemy }));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _objects.Count - 1; i >= 0; i--)
                if (_objects[i] != null) Object.DestroyImmediate(_objects[i]);
            _objects.Clear();
            ServiceLocator.Clear();
        }

        /// <summary>A group of 3 in the middle lane, from the screen-left, just off-screen.</summary>
        private SpawnRequest Request(int count = 3, IEntryOption entry = null, int side = -1) =>
            new SpawnRequest(_enemy, _line, count, entry, 0f, side);

        [UnityTest]
        public IEnumerator Spawn_PlacesTheGroupOffScreen_AndCountsIt()
        {
            var outcome = _spawner.TrySpawn(Request(), new AllowAll());
            Assert.AreEqual(SpawnStatus.Spawned, outcome.Status, outcome.Reason);
            Assert.AreEqual(3, outcome.Count);
            Assert.AreEqual(3, _pool.TotalAlive);
            Assert.AreEqual(3, _pool.AliveOf(_enemy));
            yield return null;
            var camera = _camera.GetComponent<Camera>();
            foreach (var chaser in _pool.GetComponentsInChildren<Chaser>())
                Assert.Less(camera.WorldToViewportPoint(chaser.Position).x, 0f, "Entering from the left, off-screen.");
        }

        /// <summary>During a boost the view is wider. Groups must not go looking for a hidden place far round the ring.</summary>
        [UnityTest]
        public IEnumerator Spawn_DuringABoost_StaysJustOffTheNormalScreen()
        {
            _camera.SetActive(false);
            var boost = _camera.AddComponent<FovBoostEffect>();
            Set(boost, "_targetSource", _ship);
            _camera.SetActive(true);
            Set(_spawner, "_fovBoost", boost);
            yield return null;
            _camera.GetComponent<Camera>().fieldOfView = 62f;
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(), new AllowAll()).Status);
            Assert.That(NearestMetres(), Is.InRange(18f, 22f));
        }

        [Test]
        public void LongGroups_HaveTheirNearestMemberJustOffScreen_OnBothSides([Values(-1, 1)] int side)
        {
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(20, null, side), new AllowAll()).Status);
            Assert.That(NearestMetres(), Is.InRange(18f, 22f));
        }

        [Test]
        public void WhenThereIsNoRoomNearby_TheGroupWaits_InsteadOfAppearingFarAway()
        {
            int spawned = 0;
            while (spawned < 60 && _spawner.TrySpawn(Request(20), new AllowAll()).Status == SpawnStatus.Spawned) spawned++;
            Assert.That(spawned, Is.InRange(2, 59), "Several fit above each other, then the side is full.");
            Assert.AreEqual(SpawnStatus.NoRoom, _spawner.TrySpawn(Request(20), new AllowAll()).Status);
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(20, null, 1), new AllowAll()).Status, "The other side is free.");
        }

        [UnityTest]
        public IEnumerator Enemies_FormFirst_HarmlessAndStill_ThenWakeUpTogether()
        {
            var hazards = ServiceLocator.Get<ContactHazardRegistry>();
            UseSpawnIn(duration: 0.3f);
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(), new AllowAll()).Status);
            yield return null;
            Assert.AreEqual(3, _spawner.FormingCount);
            Assert.AreEqual(3, _pool.AliveOf(_enemy), "They count for the limits.");
            Assert.AreEqual(3, new HazardBattlefield(hazards, _spawner).AliveEnemies, "And for a stage that waits for a clear.");
            Assert.AreEqual(0, hazards.Hazards.Count, "Nothing to hit or be hit by.");
            Assert.AreEqual(0, ServiceLocator.Get<ITargetRegistry>().Targets.Count);
            var effects = _spawner.GetComponentsInChildren<CylinderShooter.Effects.SpawnInEffect>();
            Assert.AreEqual(3, effects.Length);
            Vector3 place = effects[0].transform.position;
            Quaternion rotation = effects[0].transform.rotation;

            for (float t = 0f; t < 2f && _spawner.FormingCount > 0; t += Time.deltaTime) yield return null;
            Assert.AreEqual(3, hazards.Hazards.Count);
            Assert.AreEqual(3, _pool.AliveOf(_enemy), "Counted once.");
            Assert.AreEqual(0, _spawner.GetComponentsInChildren<CylinderShooter.Effects.SpawnInEffect>().Length);
            float nearest = float.MaxValue, turned = float.MaxValue;
            foreach (var chaser in _pool.GetComponentsInChildren<Chaser>())
            {
                nearest = Mathf.Min(nearest, Vector3.Distance(place, chaser.Position));
                turned = Mathf.Min(turned, Quaternion.Angle(rotation, chaser.transform.rotation));
            }
            Assert.Less(nearest, 1f, "It wakes up where it formed.");
            Assert.Less(turned, 3f, "Facing the same way.");
        }

        /// <summary>A ship at full speed flies about 20 m while a group forms: it must not have passed it by then.</summary>
        [Test]
        public void Groups_AreFurtherAheadOfAFlyingShip_ByWhatItFliesWhileTheyForm([Values(-1, 1)] int side)
        {
            UseSpawnIn(duration: 0.9f);                 // + 2 x 0.05 s between members = 1 s
            var motor = Get(_ship, "_motor");
            typeof(ShipMotor).GetProperty(nameof(ShipMotor.Velocity)).SetValue(motor, new Vector2(10f * side, 0f));
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(3, null, side), new AllowAll()).Status);
            Assert.That(NearestFormingMetres(), Is.InRange(28f, 32f), "ahead: 10 m further than the screen edge");
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(3, null, -side), new AllowAll()).Status);
            Assert.That(NearestFormingMetres(), Is.InRange(14.5f, 16f), "behind: as close as allowed");
        }

        private float NearestFormingMetres()
        {
            float nearest = float.MaxValue;
            foreach (var effect in _spawner.GetComponentsInChildren<CylinderShooter.Effects.SpawnInEffect>())
            {
                Vector3 p = effect.transform.position;
                nearest = Mathf.Min(nearest, Mathf.Abs(CylinderSpace.ShortestDelta(_ship.Position.Angle, Mathf.Atan2(p.x, p.z))) * 60f);
            }
            return nearest;
        }

        [UnityTest]
        public IEnumerator ClearingTheArena_RemovesFormingEnemiesToo()
        {
            var hazards = ServiceLocator.Get<ContactHazardRegistry>();
            UseSpawnIn(duration: 5f);
            _spawner.TrySpawn(Request(), new AllowAll());
            yield return null;
            var field = new HazardBattlefield(hazards, _spawner);
            field.RemoveAllEnemies();
            Assert.AreEqual(0, field.AliveEnemies);
            Assert.AreEqual(0, _pool.TotalAlive);
            Assert.AreEqual(0, _spawner.ActiveFormations);
            _spawner.TrySpawn(Request(), new AllowAll());
            Assert.AreEqual(3, _pool.AliveOf(_enemy), "They can be used again.");
        }

        private void UseSpawnIn(float duration)
        {
            var effect = Track(new GameObject("Effect", typeof(MeshFilter), typeof(MeshRenderer),
                typeof(CylinderShooter.Effects.SpawnInEffect)));
            effect.SetActive(false);
            var profile = Make<CylinderShooter.Effects.SpawnInProfile>();
            Set(profile, "_prefab", effect.GetComponent<CylinderShooter.Effects.SpawnInEffect>());
            Set(profile, "_duration", duration);
            Set(profile, "_formationMemberDuration", duration);
            Set(profile, "_formationInterval", 0.05f);
            Set(profile, "_formationMaxTime", 10f);
            Set(profile, "_prewarm", 3);
            Set(Get(_spawner, "_placement"), "_spawnIn", profile);
            var mesh = new Mesh();
            _objects.Add(mesh);
            Set(_enemy, "_spawnInMesh", mesh);
            typeof(EnemySpawner).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_spawner, null);
        }

        private float NearestMetres()
        {
            float nearest = float.MaxValue;
            foreach (var chaser in _pool.GetComponentsInChildren<Chaser>())
                nearest = Mathf.Min(nearest, Mathf.Abs(CylinderSpace.ShortestDelta(_ship.Position.Angle,
                    chaser.ContactPosition.Angle)) * 60f);
            return nearest;
        }

        [UnityTest]
        public IEnumerator KilledEnemies_GoBackToThePool_AndAreReused()
        {
            _spawner.TrySpawn(Request(), new AllowAll());
            yield return null;
            var first = _pool.GetComponentsInChildren<Chaser>();
            first[0].TakeHit(100);
            Assert.AreEqual(2, _pool.AliveOf(_enemy));
            foreach (var chaser in first) chaser.gameObject.SetActive(false);
            Assert.AreEqual(0, _pool.TotalAlive);
            _spawner.TrySpawn(Request(), new AllowAll());
            CollectionAssert.AreEquivalent(first, _pool.GetComponentsInChildren<Chaser>(), "The same three objects are reused.");
        }

        [Test]
        public void RefusedByTheGate_SpawnsNothing()
        {
            var outcome = _spawner.TrySpawn(Request(), new AllowAll { Verdict = SpawnVerdict.NotInStage });
            Assert.AreEqual(SpawnStatus.Refused, outcome.Status);
            Assert.AreEqual(SpawnVerdict.NotInStage, outcome.Verdict);
            Assert.AreEqual(0, _pool.TotalAlive);
        }

        [Test]
        public void AFormationRowWithoutAFormation_IsInvalid()
        {
            var empty = new EnemyFormationOption(null, 3, 3);
            var request = new SpawnRequest(_enemy, empty, 3, null, 0f, -1);
            Assert.AreEqual(SpawnStatus.Invalid, _spawner.TrySpawn(request, new AllowAll()).Status);
        }

        [Test]
        public void TheDirectorsCount_ReplacesTheFormationsOwn()
        {
            var outcome = _spawner.TrySpawn(Request(5), new AllowAll());
            Assert.AreEqual(SpawnStatus.Spawned, outcome.Status, outcome.Reason);
            Assert.AreEqual(5, _pool.AliveOf(_enemy));
        }

        [Test]
        public void AtDistance_PlacesTheGroupThatFarAlongTheRing()
        {
            var far = new EnemyEntryOption(EntryStyle.AtDistance, 120f);
            var outcome = _spawner.TrySpawn(Request(3, far, 1), new AllowAll());
            Assert.AreEqual(SpawnStatus.Spawned, outcome.Status, outcome.Reason);
            foreach (var chaser in _pool.GetComponentsInChildren<Chaser>())
            {
                float metres = Mathf.Abs(CylinderSpace.ShortestDelta(_ship.Position.Angle,
                    Mathf.Atan2(chaser.transform.position.x, chaser.transform.position.z))) * 60f;
                Assert.AreEqual(120f, metres, 5f);
            }
        }

        [Test]
        public void DeckMountedEnemies_StandOnTheRing_WhateverLaneIsAsked()
        {
            var lancer = MakeLancer(out var standing);
            var request = new SpawnRequest(lancer, standing, 1, new EnemyEntryOption(EntryStyle.AtDistance, 45f), 4f, 1);
            Assert.AreEqual(SpawnStatus.Invalid, _spawner.TrySpawn(request, new AllowAll()).Status,
                "Without the arena border there is no deck to stand on.");

            Set(Get(_spawner, "_placement"), "_arenaBorder", Make<CylinderShooter.Arena.ArenaBorderProfile>());
            var outcome = _spawner.TrySpawn(request, new AllowAll());
            Assert.AreEqual(SpawnStatus.Spawned, outcome.Status, outcome.Reason);
            Assert.AreEqual(-5.95f, _pool.GetComponentInChildren<Lancer>().ContactPosition.Height, 1e-3f,
                "The deck is 1 m below the ship's lowest height and the model's centre 1.05 m above the deck.");
        }

        [Test]
        public void EnemiesThatCanHang_GoUnderABeacon_WhenTheUpperLaneIsAsked()
        {
            var border = Make<CylinderShooter.Arena.ArenaBorderProfile>();
            Set(Get(_spawner, "_placement"), "_arenaBorder", border);
            var spitter = MakeMounted<Spitter>(Make<SpitterTuning>(), out var standing);
            Set(Get((Spitter)spitter.Prefab, "_tuning"), "_shot", Make<CylinderShooter.Combat.EnemyShotProfile>());
            ServiceLocator.Register<CylinderShooter.Combat.IEnemyShotPool>(new NoShots());
            float beaconStep = CylinderSpace.TwoPi / border.BeaconCount;

            foreach (int side in new[] { 1, -1 })
            {
                var request = new SpawnRequest(spitter, standing, 1, new EnemyEntryOption(EntryStyle.AtDistance, 35f), 4f, side);
                var outcome = _spawner.TrySpawn(request, new AllowAll());
                Assert.AreEqual(SpawnStatus.Spawned, outcome.Status, outcome.Reason);
            }
            var hanging = _pool.GetComponentsInChildren<Spitter>();
            Assert.AreEqual(2, hanging.Length);
            foreach (var one in hanging)
            {
                Assert.IsTrue(one.IsHanging);
                Assert.AreEqual(6f, one.ContactPosition.Height, 1e-3f, "Its feet touch the beacon's underside at 6.95.");
                float beacon = one.ContactPosition.Angle / beaconStep;
                Assert.AreEqual(Mathf.Round(beacon), beacon, 1e-3f, "Exactly at a beacon.");
                float metres = Mathf.Abs(CylinderSpace.ShortestDelta(0f, one.ContactPosition.Angle)) * 60f;
                Assert.That(metres, Is.InRange(35f, 47f), "The first beacon beyond the asked distance.");
                Assert.Less(Vector3.Dot(one.transform.up, Vector3.up), -0.99f, "Upside down.");
            }

            var low = new SpawnRequest(spitter, standing, 1, new EnemyEntryOption(EntryStyle.AtDistance, 80f), 0f, 1);
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(low, new AllowAll()).Status);
            Assert.AreEqual(1, System.Array.FindAll(_pool.GetComponentsInChildren<Spitter>(), s => !s.IsHanging).Length,
                "The middle and lower lanes put it on the ring.");
        }

        private sealed class NoShots : CylinderShooter.Combat.IEnemyShotPool
        {
            public CylinderShooter.Combat.EnemyShot Get() => null;
        }

        private EnemyDefinition MakeLancer(out EnemyFormationOption standing) =>
            MakeMounted<Lancer>(Make<LancerTuning>(), out standing);

        private EnemyDefinition MakeMounted<T>(ScriptableObject tuning, out EnemyFormationOption standing)
            where T : MountedEnemy
        {
            // Only has to be there: these tests never read the player's life.
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("PlayerLife requires"));
            _ship.gameObject.AddComponent<PlayerLife>();
            var prefabObject = Track(new GameObject("Mounted prefab"));
            prefabObject.SetActive(false);
            var prefab = prefabObject.AddComponent<T>();
            Set(prefab, "_tuning", tuning);
            var formation = Make<FormationDefinition>();
            Set(formation, "_shape", FormationShape.HorizontalLine);
            Set(formation, "_speed", 0f);
            var enemy = Make<EnemyDefinition>();
            Set(enemy, "_prefab", prefab);
            standing = new EnemyFormationOption(formation, 1, 1);
            return enemy;
        }

        [Test]
        public void GroupsKeepTheirSpacing()
        {
            var far = new EnemyEntryOption(EntryStyle.AtDistance, 120f);
            _spawner.TrySpawn(Request(3, far, 1), new AllowAll());
            Assert.AreEqual(SpawnStatus.Spawned, _spawner.TrySpawn(Request(3, far, 1), new AllowAll()).Status);
            var all = _pool.GetComponentsInChildren<Chaser>();
            Assert.AreEqual(6, all.Length);
            for (int i = 0; i < all.Length; i++)
                for (int j = i + 1; j < all.Length; j++)
                    Assert.Greater(Vector3.Distance(all[i].Position, all[j].Position), 1.5f, "No two on top of each other.");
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

        private static FieldInfo Field(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);

        private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
        private static object Get(object target, string name) => Field(target, name).GetValue(target);
    }
}
