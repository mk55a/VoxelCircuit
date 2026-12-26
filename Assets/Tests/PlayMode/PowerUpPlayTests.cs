using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Core.PowerUps;
using CylinderShooter.Core.Scoring;
using CylinderShooter.PowerUps;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CylinderShooter.Tests
{
    /// <summary>The twin-shot drone with a real ship and cannon: it comes, is taken by flying through it, and lasts the run.</summary>
    public sealed class PowerUpPlayTests
    {
        private sealed class FakeKills : IKillReport
        {
            public event Action<int, DestructionCause> EnemyKilled;
            public void Kill(DestructionCause cause = DestructionCause.Shot) => EnemyKilled?.Invoke(50, cause);
        }

#pragma warning disable 67
        private sealed class FakeRun : IRunEvents
        {
            public event Action RunStarted;
            public event Action<WaveInfo> WaveStarted;
            public event Action<StageInfo> StageStarted;
            public event Action<StageInfo, EndReason> StageEnded;
            public event Action<WaveInfo, EndReason> WaveEnded;
            public event Action<EndReason> RunEnded;
            public void Start() => RunStarted?.Invoke();
        }
#pragma warning restore 67

        private sealed class Bullets : IBulletPool
        {
            public readonly List<Bullet> Fired = new List<Bullet>();
            public Func<Bullet> Make;
            public Bullet Get()
            {
                var bullet = Make();
                Fired.Add(bullet);
                return bullet;
            }
        }

        private readonly List<Object> _created = new List<Object>();
        private FakeKills _kills;
        private FakeRun _run;
        private Bullets _bullets;
        private CylinderConfig _cylinder;
        private ShipController _ship;
        private MainCannon _cannon;
        private PowerUpDrop _drop;
        private PowerUpDropProfile _profile;

        [SetUp]
        public void SetUp()
        {
            _kills = new FakeKills();
            _run = new FakeRun();
            _bullets = new Bullets();
            _cylinder = Track(ScriptableObject.CreateInstance<CylinderConfig>());
            var targets = new TargetRegistry();
            _bullets.Make = () =>
            {
                var bullet = Track(new GameObject("Bullet")).AddComponent<Bullet>();
                bullet.Initialize(_cylinder.Radius, targets, b => b.gameObject.SetActive(false));
                return bullet;
            };
            ServiceLocator.Register(_cylinder);
            ServiceLocator.Register<IBulletPool>(_bullets);

            var ship = Track(new GameObject("Ship"));
            ship.SetActive(false);
            var input = ship.AddComponent<LifeTestInput>();
            _ship = ship.AddComponent<ShipController>();
            Set(_ship, "_cylinder", _cylinder);
            Set(_ship, "_tuning", Track(ScriptableObject.CreateInstance<ShipTuning>()));
            Set(_ship, "_inputSource", input);
            _cannon = ship.AddComponent<MainCannon>();
            Set(_cannon, "_tuning", Track(ScriptableObject.CreateInstance<WeaponTuning>()));
            Set(_cannon, "_aimSource", _ship);
            Set(_cannon, "_fireInput", input);
            ship.SetActive(true);

            _profile = Track(ScriptableObject.CreateInstance<PowerUpDropProfile>());
            Set(_profile, "_effect", Track(ScriptableObject.CreateInstance<MuzzlePowerUp>()));
            Set(_profile, "_killsNeeded", 2);
            Set(_profile, "_hoverHeight", 0f);
            Set(_profile, "_enterTime", 0.1f);
            Set(_profile, "_leaveTime", 0.1f);
            var drone = Track(new GameObject("Drone"));
            _drop = drone.AddComponent<PowerUpDrop>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(drone.transform, false);
            var load = new GameObject("Load");
            load.transform.SetParent(visual.transform, false);
            Set(_drop, "_profile", _profile);
            Set(_drop, "_visual", visual);
            Set(_drop, "_load", load);
            Set(_drop, "_rotors", new Transform[0]);
            _drop.Initialize(_kills, _run, _ship, null, _cylinder.Radius);
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
            foreach (var thing in _created) if (thing != null) Object.Destroy(thing);
            _created.Clear();
        }

        [UnityTest]
        public IEnumerator TheDrone_ComesAfterKills_WaitsAhead_AndGivesTwinShotsToTheShipThatFliesThroughIt()
        {
            _kills.Kill(DestructionCause.Blast);
            _kills.Kill();
            Assert.AreEqual(PowerUpDropPhase.Waiting, _drop.Phase, "only the player's own kills count");
            _kills.Kill();
            Assert.AreEqual(PowerUpDropPhase.Entering, _drop.Phase);
            yield return Seconds(0.3f);
            Assert.AreEqual(PowerUpDropPhase.Hovering, _drop.Phase, "9 m away: not taken yet");
            Vector3 place = _drop.transform.position;
            Assert.AreEqual(9f, Vector3.Distance(place, _ship.Position.ToWorld(_cylinder.Radius)), 0.4f);

            Assert.IsTrue(_cannon.TryFire(1f));
            Assert.AreEqual(1, _bullets.Fired.Count, "one bullet before");

            MoveShip(-20f / _cylinder.Radius);       // right through it in a single frame
            yield return null;
            yield return null;
            Assert.AreEqual(PowerUpDropPhase.Leaving, _drop.Phase, "a fast ship can't skip over it");

            yield return Seconds(0.3f);
            Assert.AreEqual(PowerUpDropPhase.Gone, _drop.Phase);
            _bullets.Fired.Clear();
            Assert.IsTrue(_cannon.TryFire(-1f));
            Assert.AreEqual(2, _bullets.Fired.Count, "two bullets at the same moment");
            Assert.AreEqual(0.9f, Mathf.Abs(_bullets.Fired[0].transform.position.y - _bullets.Fired[1].transform.position.y), 1e-3f);
        }

        [UnityTest]
        public IEnumerator ANewRun_TakesItAway_AndItMayComeAgain()
        {
            _kills.Kill();
            _kills.Kill();
            yield return Seconds(0.2f);
            MoveShip(-9f / _cylinder.Radius);
            yield return null;
            yield return null;
            Assert.AreEqual(2, _cannon.MuzzleCount);
            _run.Start();
            Assert.AreEqual(1, _cannon.MuzzleCount);
            Assert.AreEqual(PowerUpDropPhase.Waiting, _drop.Phase);
            _kills.Kill();
            _kills.Kill();
            Assert.AreEqual(PowerUpDropPhase.Entering, _drop.Phase);
        }

        private static IEnumerator Seconds(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private void MoveShip(float angle)
        {
            Set(_ship, "_previous", new CylinderPosition(angle, 0f));
            Set(_ship, "_current", new CylinderPosition(angle, 0f));
        }

        private T Track<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    }
}
