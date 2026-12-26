using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Enemies;
using CylinderShooter.Formations;
using CylinderShooter.Ship;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    public sealed class LancerPlayTests
    {
        private const float Radius = 60f;
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        private readonly List<Object> _objects = new List<Object>();
        private ShipController _ship;
        private PlayerLife _life;
        private Lancer _lancer;
        private MeshRenderer _model;
        private BeamEffect _beam;
        private ContactHazardRegistry _hazards;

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
            PlacePlayer(100f);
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
        public IEnumerator WarnsFirst_ThenTheBeamStopsAShipThatCrossesInOneFrame()
        {
            SpawnLancer(warning: 0.3f);
            yield return null;
            Assert.AreEqual(BeamState.Idle, _lancer.BeamState);
            Assert.IsFalse(BeamVisible, "Nothing is drawn while it sleeps.");

            int lives = _life.Lives;
            PlacePlayer(10f);
            yield return null;
            yield return null;
            Assert.AreEqual(BeamState.Charging, _lancer.BeamState);
            Assert.IsTrue(BeamVisible);
            PlacePlayer(-10f);
            yield return null;
            Assert.AreEqual(lives, _life.Lives, "Crossing the warning line is safe.");

            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(BeamState.Firing, _lancer.BeamState);
            Assert.AreEqual(_lancer.BeamFullLength, _lancer.BeamReach, 1e-3f);
            Assert.AreEqual(6.9f, _lancer.BeamStart.Height + _lancer.BeamReach, 1e-3f, "Up to the border line.");
            Assert.AreEqual(lives, _life.Lives);

            PlacePlayer(10f);
            yield return null;
            yield return null;
            Assert.AreEqual(lives - 1, _life.Lives, "20 m in one frame still hits the beam.");
            Assert.IsTrue(_lancer.IsAlive, "The beam isn't used up by the crash.");
        }

        [UnityTest]
        public IEnumerator TakesThreeHits_FlashingOnTheFirstTwo_AndTheBeamDiesWithIt()
        {
            SpawnLancer(warning: 0.01f);
            PlacePlayer(10f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(_lancer.IsBeamDeadly);
            Assert.AreEqual(1, _hazards.Beams.Count);

            int destroyed = 0;
            _lancer.Destroyed += e =>
            {
                destroyed++;
                Assert.AreEqual(DestructionCause.Shot, e.Cause);
            };
            _lancer.TakeHit(1);
            Assert.Greater(Flash, 0.5f);
            yield return new WaitForSeconds(0.25f);
            Assert.AreEqual(0f, Flash, 1e-4f, "The flash fades out completely.");
            _lancer.TakeHit(1);
            Assert.AreEqual(0, destroyed);
            _lancer.TakeHit(1);
            Assert.AreEqual(1, destroyed);
            Assert.IsFalse(_lancer.gameObject.activeSelf);
            Assert.AreEqual(0, _hazards.Beams.Count);
            Assert.AreEqual(0, _hazards.Hazards.Count);
            Assert.AreEqual(0f, Flash, 1e-4f, "A pooled Lancer doesn't come back flashing.");

            int lives = _life.Lives;
            PlacePlayer(-10f);
            yield return null;
            Assert.AreEqual(lives, _life.Lives, "The way is open again.");
        }

        private bool BeamVisible => _beam.GetComponent<MeshRenderer>().enabled;

        private float Flash
        {
            get
            {
                var block = new MaterialPropertyBlock();
                _model.GetPropertyBlock(block);
                return block.GetColor(FlashColorId).a;
            }
        }

        private void SpawnLancer(float warning)
        {
            var tuning = Make<LancerTuning>();
            Set(tuning, "_warningDuration", warning);
            var formation = Make<FormationDefinition>();
            Set(formation, "_shape", FormationShape.HorizontalLine);
            Set(formation, "_count", 1);
            Set(formation, "_speed", 0f);

            var go = Track(new GameObject("Lancer"));
            go.SetActive(false);
            _lancer = go.AddComponent<Lancer>();
            Set(_lancer, "_tuning", tuning);
            _model = new GameObject("Model").AddComponent<MeshRenderer>();
            _model.transform.SetParent(go.transform);
            var flash = go.AddComponent<HitFlash>();
            Set(flash, "_renderer", _model);
            Set(flash, "_profile", Make<HitFlashProfile>());
            var beamObject = new GameObject("Beam", typeof(MeshRenderer));
            beamObject.transform.SetParent(go.transform);
            _beam = beamObject.AddComponent<BeamEffect>();
            Set(_beam, "_beamSource", _lancer);

            var motion = new FormationMotion(formation, new CylinderPosition(0f, -5.95f), Radius, 1);
            _lancer.PrepareSpawn(_ship, motion, 0, _ => { });
            go.SetActive(true);
        }

        private void PlacePlayer(float metres)
        {
            var position = new CylinderPosition(metres / Radius, 0f);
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
