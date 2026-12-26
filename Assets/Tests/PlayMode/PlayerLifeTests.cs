using System.Collections;
using System.Reflection;
using CylinderShooter.Combat;
using CylinderShooter.Core;
using CylinderShooter.Core.Scoring;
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
        public bool Press { get; set; }
        public bool BoostHeld { get; set; }
        public bool ConsumeBoost()
        {
            bool pressed = Press;
            Press = false;
            return pressed;
        }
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
            Time.captureFramerate = 0;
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
        public IEnumerator DeathDuringBoost_KeepsTheRest_AndAHeldButtonDoesNotStartAgain()
        {
            var input = _shipObject.GetComponent<LifeTestInput>();
            input.Press = input.BoostHeld = true;
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(_ship.IsBoosting);
            _life.TryDestroy();
            Assert.IsFalse(_ship.IsBoosting);
            float left = _ship.BoostFuel;
            Assert.Less(left, 1f);
            yield return new WaitForSeconds(0.06f);
            Assert.AreEqual(PlayerStatus.Respawning, _life.Status);
            Assert.AreEqual(left, _ship.BoostFuel, "Nothing refills while there is no ship.");
            yield return new WaitForSeconds(0.2f);
            Assert.IsTrue(_life.CanControl);
            Assert.IsFalse(_ship.IsBoosting);
            Assert.Greater(_ship.BoostFuel, left);
            Assert.AreEqual(0f, _ship.HorizontalVelocity, 0.001f);
        }

        [UnityTest]
        public IEnumerator BoostRoll_IsAlwaysFinished_AlsoAfterATap([Values(0, 1, 2)] int rolls)
        {
            SetField(_shipTuning, "_boostRollCount", rolls);
            SetField(_shipTuning, "_maxBankAngle", 0f);
            _shipObject.SetActive(false);
            var banking = _shipObject.AddComponent<ShipBanking>();
            SetField(banking, "_ship", _ship);
            SetField(banking, "_model", _visual.transform);
            _shipObject.SetActive(true);
            _shipObject.GetComponent<LifeTestInput>().Press = true;     // a tap: 0.2 s of boost, 0.6 s of roll
            // Quaternion.Angle calls anything below about 0.16 degrees zero, which is what one frame turns at thousands of frames a second.
            Time.captureFramerate = 60;
            float turned = 0f;
            var last = _visual.transform.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                turned += Quaternion.Angle(last, _visual.transform.localRotation);
                last = _visual.transform.localRotation;
            }
            Assert.IsFalse(_ship.IsBoosting);
            Assert.AreEqual(360f * rolls, turned, 5f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, last), 0.05f);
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
        public IEnumerator DeathSequence_SlowsTime_AndClearsNearbyEnemies()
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
                // Until the sequence itself ends, so the check for leftover gas doesn't depend on tuned times.
                for (float giveUp = Time.realtimeSinceStartup + 5f; sequence.IsPlaying && Time.realtimeSinceStartup < giveUp;)
                    yield return null;

                Assert.IsTrue(near.Cleared, "an enemy 3 m away is caught by the blast");
                Assert.IsFalse(far.Cleared, "one 40 m away is not");
                Assert.AreEqual(false, runOver, "lives left: the run goes on");
                Assert.AreEqual(1f, Time.timeScale, "normal speed again");
                Assert.IsTrue(fireball.enabled, "glowing gas still hangs there after the blast is over");
                yield return new WaitForSecondsRealtime(1f);
                Assert.IsFalse(fireball.enabled, "and then it is gone");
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
        public IEnumerator NextShip_FormsAtTheEndOfTheWait_AndTurnsIntoTheRealOneInTheSameFrame()
        {
            // Longer than the other tests' 0.1 s, so there is a wait before it starts to form.
            object state = typeof(PlayerLife).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_life);
            SetField(state, "_respawnDelay", 0.6f);
            var go = new GameObject("Reforming");
            var child = new GameObject("Forming Ship", typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(go.transform);
            var shape = new Mesh();
            var reforming = go.AddComponent<ShipReforming>();
            SetField(reforming, "_effect", child.AddComponent<CylinderShooter.Effects.SpawnInEffect>());
            SetField(reforming, "_shape", shape);
            reforming.Initialize(_life, 0.3f);
            try
            {
                Assert.IsFalse(child.activeSelf);
                _life.TryDestroy();
                yield return null;
                Assert.IsFalse(child.activeSelf, "nothing there yet: the explosion has the stage");
                bool formed = false;
                for (float t = 0f; t < 3f && _life.Status == PlayerStatus.Respawning; t += Time.deltaTime)
                {
                    yield return null;
                    formed |= child.activeSelf;
                    Assert.AreNotEqual(child.activeSelf && _visual.activeSelf, true, "never both");
                }
                Assert.IsTrue(formed);
                Assert.IsTrue(_visual.activeSelf);
                Assert.IsFalse(child.activeSelf);
                Assert.AreEqual(PlayerStatus.Invulnerable, _life.Status);
                Assert.Less(Vector3.Distance(child.transform.position, _shipObject.transform.position), 0.01f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(shape);
            }
        }

        [UnityTest]
        public IEnumerator Chaser_FliesOn_WhileThereIsNoShip()
        {
            _enemyObject = CreateChaser();
            _enemyObject.SetActive(false);
            _life.TryDestroy();
            SetField(_enemyObject.GetComponent<Chaser>(), "_startAngleDegrees", 5f);
            SetField(_enemyObject.GetComponent<Chaser>(), "_startHeadingDegrees", 180f);   // away from where the ship was
            _enemyObject.SetActive(true);
            var chaser = _enemyObject.GetComponent<Chaser>();
            float before = chaser.ContactPosition.Angle;
            for (int i = 0; i < 3 && !_life.CanControl; i++) yield return null;
            Assert.Greater(CylinderSpace.ShortestDelta(before, chaser.ContactPosition.Angle), 0f, "it kept going");
            Assert.AreEqual(0f, chaser.ContactPosition.Height, 0.001f);
        }

        private sealed class FakeScore : IScoreReadout
        {
            public long Score => 0;
            public double Bonus { get; set; }
            public BonusPhase Phase => BonusPhase.Building;
            public event System.Action<int> BonusRaised { add { } remove { } }
            public event System.Action BonusLost { add { } remove { } }
            public event System.Action BonusSpent { add { } remove { } }
        }

        [UnityTest]
        public IEnumerator DeathSequence_ThrowsPiecesForTheBonusBeforeTheHit()
        {
            var sequence = CreateDeathSequence(out _);
            sequence.gameObject.SetActive(false);
            var fragments = sequence.gameObject.AddComponent<BlastFragments>();
            var trails = new MeshRenderer[5];
            for (int i = 0; i < trails.Length; i++)
            {
                var trail = new GameObject("Trail", typeof(MeshFilter), typeof(MeshRenderer));
                trail.transform.SetParent(sequence.transform);
                trails[i] = trail.GetComponent<MeshRenderer>();
            }
            SetField(fragments, "_trails", trails);
            SetField(fragments, "_trailProfile", ScriptableObject.CreateInstance<CylinderShooter.Effects.VapourProfile>());
            Assert.IsTrue(fragments.Initialize(ScriptableObject.CreateInstance<DeathProfile>()));
            SetField(sequence, "_fragments", fragments);
            var score = new FakeScore { Bonus = 2.0 };
            ServiceLocator.Register<IScoreReadout>(score);
            sequence.gameObject.SetActive(true);
            yield return null;
            yield return null;

            try
            {
                score.Bonus = 1.0;      // the hit took it away before the sequence even heard of it
                Assert.IsTrue(_life.TryDestroy());
                yield return new WaitForSecondsRealtime(0.6f);
                Assert.AreEqual(4, fragments.BurningCount);
                Assert.IsTrue(trails[3].enabled);
                Assert.IsFalse(trails[4].enabled);
                yield return new WaitForSecondsRealtime(2f);
                Assert.AreEqual(0, fragments.BurningCount);
                Assert.IsFalse(fragments.enabled, "costs nothing when it is over");
                Assert.IsFalse(trails[0].enabled);
            }
            finally
            {
                Time.timeScale = 1f;
                ServiceLocator.Unregister<IScoreReadout>(score);
                Object.DestroyImmediate(sequence.gameObject);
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
