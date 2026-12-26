using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Arena;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    internal sealed class FakeCylinderTarget : MonoBehaviour, ICylinderTarget
    {
        public float Angle { get; set; }
        public float Height { get; set; }
    }

    /// <summary>The hidden field at the top of the arena lights up near the limit, follows the ship and goes dark again.</summary>
    public sealed class BorderFieldTests
    {
        private readonly List<Object> _created = new List<Object>();
        private FakeCylinderTarget _ship;
        private BorderField _field;

        private void Build(bool withShip)
        {
            _ship = Track(new GameObject("Ship")).AddComponent<FakeCylinderTarget>();
            var go = Track(new GameObject("Top Field"));
            go.SetActive(false);   // fill every field first, then wake it up
            var cylinder = Track(ScriptableObject.CreateInstance<CylinderConfig>());   // heights -6..6
            var band = go.AddComponent<CylinderBand>();
            Set(band, "_cylinder", cylinder);
            _field = go.AddComponent<BorderField>();
            Set(_field, "_profile", Track(ScriptableObject.CreateInstance<ArenaBorderProfile>()));
            if (withShip) Set(_field, "_targetSource", _ship);
            go.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
        }

        [UnityTest]
        public IEnumerator Field_LightsUpAtTheTop_FollowsTheShip_AndGoesDarkAgain()
        {
            Build(true);
            yield return null;
            Assert.AreEqual(0f, _field.Reveal, "hidden while the ship is in the middle");

            _ship.Height = 6f;
            _ship.Angle = 1.25f;
            yield return new WaitForSeconds(1f);
            Assert.Greater(_field.Reveal, 0.95f);
            var properties = new MaterialPropertyBlock();
            _field.GetComponent<MeshRenderer>().GetPropertyBlock(properties);
            Assert.AreEqual(1.25f, properties.GetFloat("_ShipAngle"), 1e-4f, "the patch is over the ship");
            Assert.Greater(properties.GetFloat("_LineHeight"), 6f, "the line is above the highest flight position");

            _ship.Height = 0f;
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0f, _field.Reveal);
        }

        [UnityTest]
        public IEnumerator MissingShip_IsReported_AndTheFieldSwitchesOff()
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("BorderField: Target Source"));
            Build(false);
            yield return null;
            Assert.IsFalse(_field.enabled);
        }

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
