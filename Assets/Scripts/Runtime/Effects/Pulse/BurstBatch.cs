using CylinderShooter.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Draws all live bursts of one profile together, in a single draw call (GPU instancing). There is no object per burst:
    /// the shader works out where every part is from the burst's age, so the processor only passes a few numbers on.
    /// </summary>
    internal sealed class BurstBatch
    {
        private static readonly int BurstId = Shader.PropertyToID("_Burst");
        private static readonly int PushId = Shader.PropertyToID("_Push");
        // Round the whole arena: a burst can be anywhere on it.
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 1000f);

        private readonly LiveBursts _live;
        private readonly Matrix4x4[] _places;
        private readonly Vector4[] _bursts;
        private readonly Vector4[] _pushes;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        public BurstBatch(BurstProfile profile)
        {
            Profile = profile;
            _live = new LiveBursts(profile.MaxAtOnce);
            _places = new Matrix4x4[_live.Capacity];
            _bursts = new Vector4[_live.Capacity];
            _pushes = new Vector4[_live.Capacity];
        }

        public BurstProfile Profile { get; }

        public void Add(Vector3 position, float radius, Vector3 push) => _live.Add(position, radius, push * Profile.Push);

        public void DrawAndAge(float deltaTime)
        {
            if (_live.Count == 0) return;
            for (int i = 0; i < _live.Count; i++)
            {
                var burst = _live[i];
                _places[i] = Matrix4x4.Translate(burst.Position);
                _bursts[i] = new Vector4(burst.Age / Profile.Seconds, burst.Seed, burst.Radius * Profile.Size, Profile.Seconds);
                _pushes[i] = burst.Push;
            }
            _properties.SetVectorArray(BurstId, _bursts);
            _properties.SetVectorArray(PushId, _pushes);
            var how = new RenderParams(Profile.Material)
            {
                worldBounds = Everywhere,
                matProps = _properties,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };
            Graphics.RenderMeshInstanced(how, Profile.Mesh, 0, _places, _live.Count);
            _live.Tick(deltaTime, Profile.Seconds);
        }
    }
}
