using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    /// <summary>Boosting with a real ship: ramming, the scrap, no blast at the end, and what stays a crash.</summary>
    public sealed class BoostPlayTests
    {
        /// <summary>A tough enemy standing still in front of the ship.</summary>
        private sealed class Enemy : IContactHazard, IRamTarget, IDamageable
        {
            private readonly ContactHazardRegistry _hazards;
            private readonly TargetRegistry _targets;
            public Enemy(float metresRight, ContactHazardRegistry hazards, TargetRegistry targets, float height = 0f)
            {
                ContactPosition = new CylinderPosition(-metresRight / 60f, height);
                (_hazards = hazards).Register(this);
                (_targets = targets).Register(this);
            }
            public bool IsAlive { get; private set; } = true;
            public string KilledBy { get; private set; }
            public float Radius => 0.5f;
            public CylinderPosition PreviousContactPosition => ContactPosition;
            public CylinderPosition ContactPosition { get; }
            public Vector3 Position => ContactPosition.ToWorld(60f);
            public void DestroyOnContact() => Die("crash");
            public void DestroyByRam() => Die("ram");
            public void TakeHit(int damage) => Die("hit");
            private void Die(string by)
            {
                if (!IsAlive) return;
                IsAlive = false;
                KilledBy = by;
                _hazards.Unregister(this);
                _targets.Unregister(this);
            }
        }

        private sealed class Shot : IContactHazard
        {
            public Shot(float metresRight, ContactHazardRegistry hazards)
            {
                ContactPosition = new CylinderPosition(-metresRight / 60f, 0f);
                hazards.Register(this);
            }
            public bool IsAlive { get; private set; } = true;
            public float Radius => 0.2f;
            public CylinderPosition PreviousContactPosition => ContactPosition;
            public CylinderPosition ContactPosition { get; }
            public void DestroyOnContact() => IsAlive = false;
        }

        private readonly List<Object> _created = new List<Object>();
        private ContactHazardRegistry _hazards;
        private TargetRegistry _targets;
        private LifeTestInput _input;
        private ShipController _ship;
        private PlayerLife _life;
        private BoostRam _ram;
        private MeshRenderer _scrap;

        [SetUp]
        public void SetUp()
        {
            var cylinder = Make<CylinderConfig>();
            Set(cylinder, "_radius", 60f);
            _hazards = new ContactHazardRegistry();
            _targets = new TargetRegistry();
            ServiceLocator.Register(cylinder);
            ServiceLocator.Register(_hazards);

            var ship = Track(new GameObject("Ship"));
            ship.SetActive(false);
            _input = ship.AddComponent<LifeTestInput>();
            _ship = ship.AddComponent<ShipController>();
            _life = ship.AddComponent<PlayerLife>();
            var contact = ship.AddComponent<PlayerContact>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(ship.transform);
            Set(_ship, "_cylinder", cylinder);
            Set(_ship, "_tuning", Make<ShipTuning>());
            Set(_ship, "_inputSource", _input);
            Set(_ship, "_life", _life);
            Set(_life, "_tuning", Make<PlayerLifeTuning>());
            Set(_life, "_ship", _ship);
            Set(_life, "_visual", visual);
            Set(contact, "_ship", _ship);
            Set(contact, "_life", _life);
            Set(contact, "_cylinder", cylinder);
            ship.SetActive(true);

            var boost = Track(new GameObject("Boost"));
            var scrap = new GameObject("Scrap");
            scrap.transform.SetParent(boost.transform);
            _scrap = scrap.AddComponent<MeshRenderer>();
            _ram = boost.AddComponent<BoostRam>();
            Set(_ram, "_profile", Make<BoostProfile>());
            Set(_ram, "_scrap", _scrap);
            Assert.IsTrue(_ram.Initialize(_life, cylinder.Radius));
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
            foreach (var thing in _created) if (thing != null) Object.Destroy(thing);
            _created.Clear();
        }

        [UnityTest]
        public IEnumerator Boosting_RamsEnemies_CountsThem_AndLeavesTheOthersAloneWhenItEnds()
        {
            int lives = _life.Lives;
            var first = new Enemy(6f, _hazards, _targets);
            var second = new Enemy(8f, _hazards, _targets);
            var shot = new Shot(7f, _hazards);
            var far = new Enemy(60f, _hazards, _targets);
            var above = new Enemy(9f, _hazards, _targets, 3f);      // too high to be rammed
            var coasting = new Enemy(10.5f, _hazards, _targets);
            _input.Press = _input.BoostHeld = true;
            yield return Until(() => !second.IsAlive);

            Assert.AreEqual("ram", first.KilledBy);
            Assert.AreEqual("ram", second.KilledBy);
            Assert.IsFalse(shot.IsAlive, "Shots are cleared.");
            Assert.AreEqual(2, _ram.RammedEnemies, "but don't count as scrap.");
            yield return null;
            Assert.IsTrue(_scrap.enabled);

            _input.BoostHeld = false;
            Assert.Greater(_ship.BoostHeat, 0f);
            yield return Until(() => !coasting.IsAlive);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(above.IsAlive, "The end of a boost destroys nothing.");
            Assert.AreEqual(0f, _ship.BoostHeat, "It has cooled down.");
            Assert.AreEqual("ram", coasting.KilledBy, "Still fast right after the boost: a kill, not a crash.");
            Assert.IsTrue(far.IsAlive);
            Assert.AreEqual(0, _ram.RammedEnemies);
            yield return null;
            Assert.IsFalse(_scrap.enabled);
            Assert.AreEqual(lives, _life.Lives);
        }

        [UnityTest]
        public IEnumerator WithoutBoost_TheSameEnemyIsACrash()
        {
            var enemy = new Enemy(0.5f, _hazards, _targets);
            yield return Until(() => !enemy.IsAlive);
            Assert.AreEqual("crash", enemy.KilledBy);
            Assert.AreEqual(PlayerStatus.Respawning, _life.Status);
        }

        [UnityTest]
        public IEnumerator AfterTheBoost_TheShipCanBeHitAgain()
        {
            _input.Press = true;                    // a tap: the smallest boost
            yield return Until(() => _ship.IsBoosting);
            Assert.AreEqual(PlayerStatus.Invulnerable, _life.Status);
            yield return Until(() => !_ship.IsBoosting);
            yield return Until(() => _life.Status == PlayerStatus.Alive);
            Assert.AreEqual(0f, _ship.GetComponent<PlayerContact>().RamRadius, "Ramming ends with the protection.");
            Assert.AreEqual(0.95f, _ship.BoostFuel, 0.02f);
        }

        private static IEnumerator Until(System.Func<bool> done)
        {
            for (float t = 0f; t < 4f; t += Time.deltaTime)
            {
                if (done()) yield break;
                yield return null;
            }
            Assert.Fail("It did not happen within 4 seconds.");
        }

        private T Track<T>(T thing) where T : Object
        {
            _created.Add(thing);
            return thing;
        }

        private T Make<T>() where T : ScriptableObject => Track(ScriptableObject.CreateInstance<T>());

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
