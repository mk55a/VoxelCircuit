using CylinderShooter.Arena;
using CylinderShooter.Core;
using CylinderShooter.Core.Arena;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Scene-wide debris service: one pooled particle system that every destructible shares. Owns only what
    /// is global to all debris (rendering, gravity, drag, floor); per-destruction feel comes from a DebrisProfile.
    /// Initialised and registered as IDebrisEmitter by GameInstaller.
    /// </summary>
    public sealed class VoxelDebris : MonoBehaviour, IDebrisEmitter
    {
        [Header("Rendering")]
        [Tooltip("URP Particles/Lit, Opaque. Leave empty to create a metallic one at runtime.")]
        [SerializeField] private Material _material;
        [Tooltip("Leave empty to use Unity's built-in cube.")]
        [SerializeField] private Mesh _mesh;
        [SerializeField, Min(100)] private int _maxParticles = 4000;

        [Header("Physics (shared by all debris)")]
        [SerializeField, Min(0f)] private float _gravityMultiplier = 1.4f;
        [SerializeField, Range(0f, 5f)] private float _drag = 0.6f;
        [SerializeField] private bool _collideWithFloor = true;
        [Tooltip("The scene's base ring (Tuning/World/ArenaBorderProfile): debris lands only on the ring and falls past it " +
                 "everywhere else. Empty = an endless flat floor, for scenes without a ring.")]
        [SerializeField] private ArenaBorderProfile _border;
        [Tooltip("Endless floor only: its height = the play area's minimum height minus this.")]
        [SerializeField] private float _floorBelowPlayArea = 1f;
        [SerializeField, Range(0f, 1f)] private float _bounce = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _bounceDamping = 0.4f;

        [Tooltip("Base ring only: how quickly a piece lying on the ring stops sliding, per second.")]
        [SerializeField, Range(0f, 30f)] private float _friction = 8f;
        [Tooltip("Base ring only: pieces that land slower than this (m/s) don't bounce any more.")]
        [SerializeField, Range(0f, 5f)] private float _restSpeed = 0.8f;

        private ParticleSystem _system;
        private RingDeck _deck;
        private JobHandle _landing;
        private bool _landsOnRing;
        private float _busyUntil;
        private ParticleSystem.EmitParams _emit;

        public void Initialize(CylinderConfig cylinder)
        {
            if (_system != null) return;
            if (cylinder == null)
            {
                Debug.LogError("VoxelDebris requires a cylinder config.", this);
                enabled = false;
                return;
            }

            // On this object, because Unity only offers the ring's landing job to scripts next to the particle system.
            if (!TryGetComponent(out _system)) _system = gameObject.AddComponent<ParticleSystem>();
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ConfigureMain();
            ConfigureMotion();
            _landsOnRing = _collideWithFloor && _border != null;
            if (_landsOnRing)
                _deck = new RingDeck(cylinder.Radius, cylinder.MinHeight - _border.DeckBelowLimit, _border.Ring,
                    Allocator.Persistent);
            else if (_collideWithFloor) ConfigureFloor(cylinder.MinHeight - _floorBelowPlayArea);
            ConfigureRenderer(GetComponent<ParticleSystemRenderer>());

            _emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            _system.Play();
        }

        private void OnParticleUpdateJobScheduled()
        {
            // Don't ask the particle system anything here (not even its particle count): Unity is still scheduling its
            // update, and reading it corrupts the system's bounds now and then.
            if (!_landsOnRing || Time.time > _busyUntil) return;
            _landing = new DebrisLandingJob
            {
                Deck = _deck,
                Landing = new DebrisLanding(_bounce, _bounceDamping, _friction, _restSpeed),
                DeltaTime = Time.deltaTime
            }.Schedule(_system);
        }

        private void OnDestroy()
        {
            if (!_landsOnRing) return;
            _landing.Complete();                    // it may still be reading the ring
            _deck.Dispose();
        }

        public void Emit(VoxelShape shape, Transform model, Vector3 push, DebrisProfile profile, float burstForce = 1f)
        {
            if (_system == null || shape == null || shape.Count == 0 || model == null || profile == null) return;

            _busyUntil = Mathf.Max(_busyUntil, Time.time + Mathf.Max(profile.Lifetime.x, profile.Lifetime.y) + 0.1f);
            int stride = DebrisMath.Stride(shape.Count, profile.MaxPieces);
            float size = shape.VoxelSize * DebrisMath.SizeForStride(stride) * profile.SizeMultiplier * model.lossyScale.x;
            Vector3 center = model.position;
            Vector3 towardCamera = CylinderSpace.Outward(Mathf.Atan2(center.x, center.z));
            Vector3 startRotation = model.rotation.eulerAngles;
            Color32 uniform = profile.UniformColor;
            bool useUniform = profile.ColorMode == DebrisColorMode.Uniform;

            // Random starting offset so a capped burst doesn't always pick the same cubes.
            for (int i = stride > 1 ? Random.Range(0, stride) : 0; i < shape.Count; i += stride)
            {
                Vector3 world = model.TransformPoint(shape.Positions[i]);
                Vector3 fromCenter = world - center;
                Vector3 outward = fromCenter.sqrMagnitude > 1e-6f ? fromCenter.normalized : Random.onUnitSphere;

                _emit.position = world;
                Vector3 velocity = outward * (Range(profile.BurstSpeed) * burstForce)
                    + push * Range(profile.PushSpeed)
                    + Vector3.up * Range(profile.UpSpeed)
                    + towardCamera * Range(profile.TowardCameraSpeed)
                    + Random.insideUnitSphere * 0.5f;
                Vector3 awayFromCity = new Vector3(world.x, 0f, world.z).normalized;
                _emit.velocity = DebrisMath.KeepOutOfArena(velocity, awayFromCity, profile.OffTheRing);
                _emit.startColor = useUniform ? uniform : shape.Colors[i];
                _emit.startSize = size;
                _emit.startLifetime = Range(profile.Lifetime);
                _emit.rotation3D = startRotation;
                _emit.angularVelocity3D = Random.insideUnitSphere * profile.MaxSpinDegreesPerSecond;
                _system.Emit(_emit, 1);
            }
        }

        private void ConfigureMain()
        {
            var main = _system.main;
            main.playOnAwake = false;
            main.loop = true;                       // stays "playing" so emitted pieces keep simulating
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = _gravityMultiplier;
            main.maxParticles = _maxParticles;
            main.startRotation3D = true;

            var emission = _system.emission;
            emission.enabled = false;               // pieces only come from Emit()
            var shape = _system.shape;
            shape.enabled = false;
        }

        private void ConfigureMotion()
        {
            var limit = _system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1000f;                    // no speed cap, only air drag
            limit.dampen = 0f;
            limit.drag = _drag;

            var size = _system.sizeOverLifetime;
            size.enabled = true;                    // full size, then shrink away at the end
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
        }

        private void ConfigureFloor(float height)
        {
            var floor = new GameObject("Debris Floor").transform;
            floor.SetParent(transform, false);
            floor.SetPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.identity);   // plane normal = up

            var collision = _system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.SetPlane(0, floor);
            collision.bounce = _bounce;
            collision.dampen = _bounceDamping;
            collision.lifetimeLoss = 0f;
        }

        private void ConfigureRenderer(ParticleSystemRenderer renderer)
        {
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = _mesh != null ? _mesh : Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.alignment = ParticleSystemRenderSpace.World;   // each cube keeps its own world rotation
            renderer.enableGPUInstancing = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = _material != null ? _material : CreateFallbackMaterial();
        }

        private static float Range(Vector2 range) => Random.Range(range.x, range.y);

        private Material CreateFallbackMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
            if (shader == null)
            {
                Debug.LogError("VoxelDebris requires a material (URP Particles/Lit was not found).", this);
                return null;
            }
            var material = new Material(shader) { name = "Voxel Debris (runtime)", enableInstancing = true };
            material.SetFloat("_Metallic", 0.6f);
            material.SetFloat("_Smoothness", 0.5f);
            return material;
        }
    }
}
