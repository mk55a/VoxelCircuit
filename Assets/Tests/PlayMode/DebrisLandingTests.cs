using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CylinderShooter.Arena;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CylinderShooter.Tests
{
    /// <summary>The shared debris effect in the real particle system: on the ring, past it, and never into the city.</summary>
    public sealed class DebrisLandingTests
    {
        private const float DeckTop = -7f;      // CylinderConfig's default lowest height (-6) minus the ring's 1 m
        private const float RingReach = 1.31f;

        private readonly List<Object> _created = new List<Object>();
        private readonly ParticleSystem.Particle[] _pieces = new ParticleSystem.Particle[4000];
        private VoxelDebris _debris;
        private float _radius;

        [SetUp]
        public void SetUp()
        {
            Time.captureFramerate = 120;     // the game's frame rate, and the same steps every run
            var cylinder = Track(ScriptableObject.CreateInstance<CylinderConfig>());
            _radius = cylinder.Radius;
            _debris = Track(new GameObject("Debris")).AddComponent<VoxelDebris>();
            typeof(VoxelDebris).GetField("_border", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_debris, Track(ScriptableObject.CreateInstance<ArenaBorderProfile>()));
            _debris.Initialize(cylinder);
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            foreach (var o in _created) if (o != null) Object.Destroy(o);
            _created.Clear();
        }

        [UnityTest]
        public IEnumerator Burst_LandsOnTheRing_OrFallsPastIt_AndNeverGoesIntoTheCity()
        {
            for (int i = 0; i < 6; i++) Burst(i * 0.4f);
            yield return new WaitForSeconds(2.2f);

            int count = _debris.GetComponent<ParticleSystem>().GetParticles(_pieces);
            int resting = 0, fallen = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = _pieces[i].position;
                float offset = new Vector2(p.x, p.z).magnitude - _radius;
                Assert.Greater(offset, -0.6f, "nothing flies into the arena (the model itself reaches 0.5 m in)");
                if (p.y < DeckTop - 0.2f) fallen++;
                else if (p.y < DeckTop + 0.15f)
                {
                    resting++;
                    // A piece may be passing this height on its way down, but none may lie there beyond the ring.
                    if (_pieces[i].velocity.y > -1f) Assert.Less(offset, RingReach, "nothing lies on thin air");
                }
            }
            Assert.Greater(resting, 20, "some land on the ring");
            Assert.Greater(fallen, 20, "some fall past it");
        }

        [UnityTest]
        public IEnumerator Destroying_WhilePiecesAreLanding_IsSafe()
        {
            Burst(0f);
            yield return new WaitForSeconds(0.3f);
            Object.Destroy(_debris.gameObject);
            yield return null;                  // an error in the log would fail this test
            Assert.IsTrue(_debris == null);
        }

        private void Burst(float angle)
        {
            var model = Track(new GameObject("Model")).transform;
            model.position = CylinderSpace.ToWorld(angle, -4f, _radius);
            var json = new System.Text.StringBuilder("{\"name\":\"T\",\"voxelSize\":0.1," +
                "\"palette\":[{\"name\":\"a\",\"hex\":\"#FF0000\",\"emissive\":false}],\"voxels\":[");
            for (int i = 0; i < 100; i++)
                json.Append(i > 0 ? "," : "").Append("{\"p\":[").Append(i % 5 * 0.1f - 0.2f).Append(',')
                    .Append(i / 5 % 5 * 0.1f - 0.2f).Append(',').Append(i / 25 * 0.1f - 0.15f).Append("],\"c\":0}");
            _debris.Emit(VoxelShape.Parse(json.Append("]}").ToString()), model, CylinderSpace.Tangent(angle),
                Track(ScriptableObject.CreateInstance<DebrisProfile>()));
        }

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }
    }
}
