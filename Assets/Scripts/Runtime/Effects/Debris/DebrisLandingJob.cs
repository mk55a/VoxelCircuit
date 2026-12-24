using CylinderShooter.Core;
using CylinderShooter.Core.Arena;
using Unity.Burst;
using UnityEngine;
using UnityEngine.ParticleSystemJobs;

namespace CylinderShooter.Effects
{
    /// <summary>
    /// Lands every debris piece on the base ring. Unity's own particle collision only knows endless flat planes or physics
    /// colliders; this knows the ring's exact shape, and runs on a worker thread, so it doesn't hold up the frame.
    /// </summary>
    [BurstCompile]
    public struct DebrisLandingJob : IJobParticleSystem
    {
        public RingDeck Deck;
        public DebrisLanding Landing;
        public float DeltaTime;

        public void Execute(ParticleSystemJobData particles)
        {
            var px = particles.positions.x;
            var py = particles.positions.y;
            var pz = particles.positions.z;
            var vx = particles.velocities.x;
            var vy = particles.velocities.y;
            var vz = particles.velocities.z;
            var sizes = particles.sizes.x;

            for (int i = 0; i < particles.count; i++)
            {
                var position = new Vector3(px[i], py[i], pz[i]);
                var velocity = new Vector3(vx[i], vy[i], vz[i]);
                if (!Landing.Resolve(ref position, ref velocity, sizes[i] * 0.5f, DeltaTime, Deck)) continue;
                py[i] = position.y;
                vx[i] = velocity.x;
                vy[i] = velocity.y;
                vz[i] = velocity.z;
            }
        }
    }
}
