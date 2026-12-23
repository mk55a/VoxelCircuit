using System.Collections;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Enemies;
using CylinderShooter.PowerUps;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    public sealed class LifeTestInput : MonoBehaviour, IShipInput, IFireInput
    {
        public Vector2 Move => Vector2.zero;
        public bool ConsumeBoost() => false;
        public int FireDirection => 0;
    }

    /// <summary>Something the death blast can clear, standing still where a test puts it.</summary>
    public sealed class FakeBlastTarget : MonoBehaviour, IDamageable, IBlastTarget
    {
        public bool Cleared { get; private set; }
        public bool IsAlive => !Cleared;
        public Vector3 Position => transform.position;
        public float Radius => 0.5f;
        public void TakeHit(int damage) { }
        public void DestroyByBlast() => Cleared = true;
    }

    /// <summary>A hazard whose destruction also destroys others (like a mine's blast hitting its formation).</summary>
    public sealed class FakeChainHazard : IContactHazard
    {
        private readonly ContactHazardRegistry _registry;
        public readonly System.Collections.Generic.List<FakeChainHazard> TakesWithIt =
            new System.Collections.Generic.List<FakeChainHazard>();

        public FakeChainHazard(ContactHazardRegistry registry, CylinderPosition position)
        {
            _registry = registry;
            ContactPosition = PreviousContactPosition = position;
            registry.Register(this);
        }

        public bool IsAlive { get; private set; } = true;
        public float Radius => 0.5f;
        public CylinderPosition PreviousContactPosition { get; }
        public CylinderPosition ContactPosition { get; }

        public void DestroyOnContact()
        {
            if (!IsAlive) return;
            IsAlive = false;
            _registry.Unregister(this);
            foreach (var other in TakesWithIt) other.DestroyOnContact();
        }
    }

    public class PlayerLifeTests
    {
        private GameObject _shipObject;
        private GameObject _enemyObject;
        private GameObject _secondEnemyObject;
        private GameObject _cannonObject;
        private CylinderConfig _cylinder;
        private PlayerLifeTuning _lifeTuning;
        private ShipTuning _shipTuning;
        private DrifterTuning _drifterTuning;
        private ChaserTuning _chaserTuning;
        private TargetRegistry _targets;
        private ContactHazardRegistry _hazards;
        private PlayerLife _life;
        private ShipController _ship;
        private GameObject _visual;
        private WeaponTuning _weaponTuning;
        private TestBulletPool _pool;

        private sealed class TestBulletPool : IBulletPool
        {
            public Bullet Get()
            {
                Assert.Fail("A destroyed ship must not request a bullet.");
                return null;
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _cylinder = ScriptableObject.CreateInstance<CylinderConfig>();
            _lifeTuning = ScriptableObject.CreateInstance<PlayerLifeTuning>();
            _shipTuning = ScriptableObject.CreateInstance<ShipTuning>();
            _drifterTuning = ScriptableObject.CreateInstance<DrifterTuning>();
            _chaserTuning = ScriptableObject.CreateInstance<ChaserTuning>();
            _weaponTuning = ScriptableObject.CreateInstance<WeaponTuning>();
            _pool = new TestBulletPool();
            SetField(_lifeTuning, "_respawnDelay", 0.1f);
            SetField(_lifeTuning, "_invulnerabilityDuration", 0.5f);
            _targets = new TargetRegistry();
            _hazards = new ContactHazardRegistry();
            ServiceLocator.Register(_cylinder);
            ServiceLocator.Register<ITargetRegistry>(_targets);
            ServiceLocator.Register(_hazards);
            ServiceLocator.Register<IBulletPool>(_pool);
            _shipObject = new GameObject("Test ship");
            _shipObject.SetActive(false);
            var input = _shipObject.AddComponent<LifeTestInput>();
            _ship = _shipObject.AddComponent<ShipController>();
            _life = _shipObject.AddComponent<PlayerLife>();
            var contact = _shipObject.AddComponent<PlayerContact>();
            _visual = new GameObject("Visual");
            _visual.transform.SetParent(_shipObject.transform);
            SetField(_ship, "_cylinder", _cylinder);
            SetField(_ship, "_tuning", _shipTuning);
            SetField(_ship, "_inputSource", input);
            SetField(_ship, "_life", _life);
            SetField(_life, "_tuning", _lifeTuning);
            SetField(_life, "_ship", _ship);
            SetField(_life, "_visual", _visual);
            SetField(contact, "_ship", _ship);
            SetField(contact, "_life", _life);
            SetField(contact, "_cylinder", _cylinder);
            _shipObject.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_enemyObject);
            Object.DestroyImmediate(_secondEnemyObject);
            Object.DestroyImmediate(_shipObject);
            Object.DestroyImmediate(_cannonObject);
            ServiceLocator.Unregister(_cylinder);
            ServiceLocator.Unregister<ITargetRegistry>(_targets);
            ServiceLocator.Unregister(_hazards);
            ServiceLocator.Unregister<IBulletPool>(_pool);
            Object.DestroyImmediate(_cylinder);
            Object.DestroyImmediate(_lifeTuning);
            Object.DestroyImmediate(_shipTuning);
            Object.DestroyImmediate(_drifterTuning);
            Object.DestroyImmediate(_chaserTuning);
            Object.DestroyImmediate(_weaponTuning);
        }

        [UnityTest]
        public IEnumerator Contact_RespawnsAtDeathPositionAndDestroysInvulnerableEnemies()
        {
            _enemyObject = CreateDrifter();
            yield return null;
            Assert.AreEqual(PlayerStatus.Respawning, _life.Status);
            Assert.AreEqual(2, _life.Lives);
            Assert.IsFalse(_enemyObject.activeSelf);
            Assert.IsFalse(_visual.activeSelf);
            Vector3 deathPosition = _ship.Position.ToWorld(_cylinder.Radius);
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(PlayerStatus.Invulnerable, _life.Status);
            Assert.IsTrue(_visual.activeSelf);
            Assert.That(Vector3.Distance(deathPosition, _ship.Position.ToWorld(_cylinder.Radius)), Is.LessThan(0.001f));
            Assert.AreEqual(0f, _ship.HorizontalVelocity, 0.001f);

            _secondEnemyObject = CreateChaser();
            yield return null;
            Assert.IsFalse(_secondEnemyObject.activeSelf);
            Assert.AreEqual(2, _life.Lives);
            Assert.AreEqual(PlayerStatus.Invulnerable, _life.Status);
        }

        [UnityTest]
        public IEnumerator SimultaneousContacts_ConsumeOnlyOneLife()
        {
            _enemyObject = CreateDrifter();
            _secondEnemyObject = CreateChaser();
            yield return null;
            Assert.AreEqual(2, _life.Lives);
            Assert.AreEqual(PlayerStatus.Respawning, _life.Status);
            Assert.IsFalse(_enemyObject.activeSelf);
            Assert.IsFalse(_secondEnemyObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator DummyContact_DoesNotDamagePlayer()
        {
            _enemyObject = new GameObject("Dummy");
            _enemyObject.SetActive(false);
            var renderer = _enemyObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var dummy = _enemyObject.AddComponent<TargetDummy>();
            SetField(dummy, "_body", renderer);
            _enemyObject.SetActive(true);
            yield return null;
            Assert.AreEqual(PlayerStatus.Alive, _life.Status);
            Assert.AreEqual(3, _life.Lives);
            Assert.IsTrue(dummy.IsAlive);
            Object.DestroyImmediate(renderer.sharedMaterial);
        }

        [UnityTest]
        public IEnumerator DeathDuringBoost_PausesFullCooldownUntilRespawn()
        {
            var boost = (BoostAbility)typeof(ShipController)
                .GetField("_boost", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_ship);
            Assert.IsTrue(boost.TryActivate());
            _life.TryDestroy();
            Assert.IsFalse(boost.IsActive);
            float cooldown = boost.CooldownRemaining;
            Assert.AreEqual(_shipTuning.BoostCooldown, cooldown, 0.001f);
            yield return new WaitForSeconds(0.06f);
            Assert.AreEqual(PlayerStatus.Respawning, _life.Status);
            Assert.AreEqual(cooldown, boost.CooldownRemaining, 0.001f);
            yield return new WaitForSeconds(0.15f);
            Assert.Less(boost.CooldownRemaining, cooldown);
            Assert.AreEqual(0f, _ship.HorizontalVelocity, 0.001f);
        }

        [TestCase(0, 0f)]
        [TestCase(1, 90f)]
        [TestCase(2, 180f)]
        public void BoostRoll_UsesConfiguredCountAndReturnsToBank(int rolls, float quarterAngle)
        {
            SetField(_shipTuning, "_boostRollCount", rolls);
            SetField(_shipTuning, "_maxBankAngle", 0f);
            var banking = _shipObject.AddComponent<ShipBanking>();
            banking.enabled = false;
            SetField(banking, "_ship", _ship);
            SetField(banking, "_model", _visual.transform);
            var boost = (BoostAbility)typeof(ShipController)
                .GetField("_boost", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_ship);
            Assert.IsTrue(boost.TryActivate());
            boost.Tick(_shipTuning.BoostDuration * 0.25f);
            banking.SendMessage("LateUpdate");
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 0f, quarterAngle), _visual.transform.localRotation), 0.01f);
            boost.Tick(_shipTuning.BoostDuration);
            banking.SendMessage("LateUpdate");
            Assert.Less(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), 0.01f);
        }

        [Test]
        public void InterruptedBoost_RestoresModelBank()
        {
            SetField(_shipTuning, "_maxBankAngle", 0f);
            var banking = _shipObject.AddComponent<ShipBanking>();
            banking.enabled = false;
            SetField(banking, "_ship", _ship);
            SetField(banking, "_model", _visual.transform);
            var boost = (BoostAbility)typeof(ShipController)
                .GetField("_boost", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_ship);
            Assert.IsTrue(boost.TryActivate());
            boost.Tick(_shipTuning.BoostDuration * 0.25f);
            banking.SendMessage("LateUpdate");
            Assert.Greater(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), 80f);
            _life.TryDestroy();
            banking.SendMessage("LateUpdate");
            Assert.Less(Quaternion.Angle(Quaternion.identity, _visual.transform.localRotation), 0.01f);
        }

        [Test]
        public void DestroyedShip_CannotFire()
        {
            _cannonObject = new GameObject("Test cannon");
            _cannonObject.SetActive(false);
            var input = _cannonObject.AddComponent<LifeTestInput>();
            var cannon = _cannonObject.AddComponent<MainCannon>();
            SetField(cannon, "_tuning", _weaponTuning);
            SetField(cannon, "_aimSource", _ship);
            SetField(cannon, "_fireInput", input);
            SetField(cannon, "_life", _life);
            _cannonObject.SetActive(true);
            _life.TryDestroy();
            Assert.IsFalse(cannon.TryFire(1f));
        }

        [UnityTest]
        public IEnumerator TwinShots_AreKeptWhenAShipIsLost()
        {
            _cannonObject = new GameObject("Test cannon");
            _cannonObject.SetActive(false);
            var input = _cannonObject.AddComponent<LifeTestInput>();
            var cannon = _cannonObject.AddComponent<MainCannon>();
            SetField(cannon, "_tuning", _weaponTuning);
            SetField(cannon, "_aimSource", _ship);
            SetField(cannon, "_fireInput", input);
            SetField(cannon, "_life", _life);
            _cannonObject.SetActive(true);
            cannon.SetMuzzles(new[] { 0.45f, -0.45f });
            _life.TryDestroy();
            Assert.IsFalse(_life.CanControl);
            for (float t = 0f; t < 2f && !_life.CanControl; t += Time.deltaTime) yield return null;
            Assert.IsTrue(_life.CanControl, "the next ship is flying");
            Assert.AreEqual(2, cannon.MuzzleCount);
        }

        [UnityTest]
        public IEnumerator Shield_BurstsWhatTouchesItsEdge_ProtectsTheShip_AndEnds()
        {
            var shieldObject = new GameObject("Shield");
            var bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.transform.SetParent(shieldObject.transform, false);
            var profile = ScriptableObject.CreateInstance<ShieldProfile>();
            SetField(profile, "_grace", 0.05f);
            var shield = shieldObject.AddComponent<PlayerShield>();
            SetField(shield, "_profile", profile);
            SetField(shield, "_bubble", bubble.GetComponent<MeshRenderer>());
            Assert.IsTrue(shield.Initialize(_life, _cylinder.Radius));
            Assert.IsFalse(bubble.activeSelf);
            int lives = _life.Lives;
            try
            {
                Assert.IsTrue(shield.Raise(0.6f));
                Assert.AreEqual(profile.Radius, _life.ContactRadius);
                var ship = _ship.Position;
                // Between the ship's own radius and the shield's: only the shield touches it.
                var hazard = new ShieldTestHazard { ContactPosition = ship.WithHeight(ship.Height + 1.2f) };
                _hazards.Register(hazard);
                yield return null;
                yield return null;
                Assert.IsTrue(bubble.activeSelf);
                Assert.IsFalse(hazard.IsAlive, "it burst on the shield");
                Assert.AreEqual(lives, _life.Lives);
                Assert.Less(Vector3.Distance(shieldObject.transform.position, _shipObject.transform.position), 0.01f);

                for (float t = 0f; t < 0.8f; t += Time.deltaTime) yield return null;
                Assert.IsFalse(bubble.activeSelf);
                Assert.IsFalse(shield.IsUp);
                Assert.Less(_life.ContactRadius, profile.Radius);
                Assert.AreEqual(PlayerStatus.Alive, _life.Status, "it can be hit again");
                Assert.IsTrue(_life.TryDestroy());
                Assert.IsFalse(shield.Raise(1f), "no ship, no shield");
            }
            finally
            {
                Object.DestroyImmediate(shieldObject);
                Object.DestroyImmediate(profile);
            }
        }

        [Test]
        public void HealthPowerUp_AddsOneShip()
        {
            var effect = ScriptableObject.CreateInstance<ExtraShipPowerUp>();
            int lives = _life.Lives;
            Assert.IsTrue(effect.Apply(_ship));
            effect.Remove(_ship);
            Assert.AreEqual(lives + 1, _life.Lives, "and a new run doesn't take it back");
            Object.DestroyImmediate(effect);
        }

        private sealed class ShieldTestHazard : IContactHazard
        {
            public bool IsAlive { get; private set; } = true;
            public float Radius => 0.1f;
            public CylinderPosition PreviousContactPosition => ContactPosition;
            public CylinderPosition ContactPosition { get; set; }
            public void DestroyOnContact() => IsAlive = false;
        }

        private GameObject CreateDrifter()
        {
            var enemy = new GameObject("Drifter");
            enemy.SetActive(false);
            var drifter = enemy.AddComponent<Drifter>();
            SetField(drifter, "_tuning", _drifterTuning);
            enemy.SetActive(true);
            return enemy;
        }

        private GameObject CreateChaser()
        {
            var enemy = new GameObject("Chaser");
            enemy.SetActive(false);
            var chaser = enemy.AddComponent<Chaser>();
            SetField(chaser, "_tuning", _chaserTuning);
            SetField(chaser, "_target", _ship);
            enemy.SetActive(true);
            return enemy;
        }

        /// <summary>The bug the owner hit: a mine's blast removed other hazards while contact was still looping.</summary>
        [UnityTest]
        public IEnumerator Contact_WhereOneHazardDestroysOthers_DoesNotBreak()
        {
            var at = _ship.Position;
            var mine = new FakeChainHazard(_hazards, at);
            var mateA = new FakeChainHazard(_hazards, at);
            var mateB = new FakeChainHazard(_hazards, at);
            mine.TakesWithIt.Add(mateA);
            mine.TakesWithIt.Add(mateB);
            mateA.TakesWithIt.Add(mine);
            yield return null;   // PlayerContact.LateUpdate runs; it used to throw here

            Assert.IsFalse(mine.IsAlive);
            Assert.IsFalse(mateA.IsAlive);
            Assert.IsFalse(mateB.IsAlive);
            Assert.AreEqual(0, _hazards.Hazards.Count);
            Assert.AreEqual(2, _life.Lives, "one life lost, not one per hazard");
        }

        private PlayerDeathSequence CreateDeathSequence(out MeshRenderer fireball)
        {
            var go = new GameObject("Player Death");
            go.SetActive(false);
            var ball = new GameObject("Fireball", typeof(MeshFilter), typeof(MeshRenderer));
            ball.transform.SetParent(go.transform);
            fireball = ball.GetComponent<MeshRenderer>();
            var sequence = go.AddComponent<PlayerDeathSequence>();
            SetField(sequence, "_life", _life);
            SetField(sequence, "_profile", ScriptableObject.CreateInstance<DeathProfile>());
            SetField(sequence, "_fireball", fireball);
            go.SetActive(true);
            return sequence;
        }

        private FakeBlastTarget CreateBlastTarget(Vector3 offset)
        {
            var target = new GameObject("Blast target").AddComponent<FakeBlastTarget>();
            target.transform.position = _ship.Position.ToWorld(_cylinder.Radius) + offset;
            _targets.Register(target);
            return target;
        }

        [UnityTest]
        public IEnumerator DeathSequence_SlowsTime_ClearsNearbyEnemies_AndBringsTheShipBack()
        {
            var sequence = CreateDeathSequence(out var fireball);
            var near = CreateBlastTarget(new Vector3(0f, 3f, 0f));
            var far = CreateBlastTarget(new Vector3(0f, 40f, 0f));
            bool? runOver = null;
            sequence.Finished += over => runOver = over;
            yield return null;   // Start finds the target registry

            try
            {
                Assert.IsTrue(_life.TryDestroy());
                Assert.IsTrue(sequence.IsPlaying);
                Assert.IsTrue(fireball.enabled);
                yield return null;
                Assert.Less(Time.timeScale, 0.5f, "slow motion at impact");
                yield return new WaitForSecondsRealtime(1.5f);

                Assert.IsTrue(near.Cleared, "an enemy 3 m away is caught by the blast");
                Assert.IsFalse(far.Cleared, "one 40 m away is not");
                Assert.AreEqual(false, runOver, "lives left: the run goes on");
                Assert.AreNotEqual(PlayerStatus.Respawning, _life.Status, "the ship is back");
                Assert.AreEqual(1f, Time.timeScale, "normal speed again");
                Assert.IsFalse(fireball.enabled);
            }
            finally
            {
                Time.timeScale = 1f;
                Object.DestroyImmediate(sequence.gameObject);
                Object.DestroyImmediate(near.gameObject);
                Object.DestroyImmediate(far.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator DeathSequence_OnTheLastLife_EndsTheRun()
        {
            var sequence = CreateDeathSequence(out _);
            bool? runOver = null;
            sequence.Finished += over => runOver = over;
            _life.RemoveLives(_life.Lives - 1);   // LIVES x1: the last ship
            yield return null;

            try
            {
                Assert.IsTrue(_life.TryDestroy());
                Assert.AreEqual(0, _life.Lives);
                Assert.AreEqual(PlayerStatus.Dead, _life.Status);
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.AreEqual(true, runOver);
                Assert.AreEqual(PlayerStatus.Dead, _life.Status, "no respawn");
                Assert.IsFalse(_visual.activeSelf);
            }
            finally
            {
                Time.timeScale = 1f;
                Object.DestroyImmediate(sequence.gameObject);
            }
        }

        private static void SetField(object target, string name, object value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
