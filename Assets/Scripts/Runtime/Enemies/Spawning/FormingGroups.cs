using System.Collections.Generic;
using CylinderShooter.Core;
using CylinderShooter.Effects;
using CylinderShooter.Formations;
using UnityEngine;

namespace CylinderShooter.Enemies
{
    /// <summary>
    /// The groups that are still materialising. Their enemies stay switched off in the pool until the whole group has
    /// formed, so no enemy needs a special "harmless" state: nothing can hit them, and they can't move or attack.
    /// </summary>
    internal sealed class FormingGroups
    {
        private sealed class Group
        {
            public readonly List<IFormationMember> Members = new List<IFormationMember>();
            public readonly List<SpawnInEffect> Effects = new List<SpawnInEffect>();
            public FormationMotion Motion;
            public float Elapsed;
        }

        private readonly SpawnInProfile _profile;
        private readonly EnemyPool _enemies;
        private readonly float _radius;
        private readonly ObjectPool<SpawnInEffect> _effects;
        private readonly ObjectPool<Group> _groupPool = new ObjectPool<Group>(() => new Group(), prewarm: 8);
        private readonly List<Group> _groups = new List<Group>();

        public FormingGroups(SpawnInProfile profile, EnemyPool enemies, float cylinderRadius, Transform effectsParent)
        {
            _profile = profile;
            _enemies = enemies;
            _radius = cylinderRadius;
            _effects = new ObjectPool<SpawnInEffect>(
                create: () =>
                {
                    var effect = Object.Instantiate(profile.Prefab, effectsParent);
                    effect.Initialize();
                    return effect;
                },
                onRelease: effect => effect.Hide(),
                prewarm: profile.Prewarm);
        }

        /// <summary>Enemies in all groups that are still forming.</summary>
        public int Count { get; private set; }

        public bool IsForming(FormationMotion motion)
        {
            for (int i = 0; i < _groups.Count; i++)
                if (_groups[i].Motion == motion) return true;
            return false;
        }

        public void Begin(FormationMotion motion)
        {
            var group = _groupPool.Get();
            group.Motion = motion;
            group.Elapsed = 0f;
            _groups.Add(group);
        }

        /// <summary>Adds a member, already prepared but not active, to the group begun last.</summary>
        public void Add(IFormationMember member, Mesh shape)
        {
            var group = _groups[_groups.Count - 1];
            var effect = _effects.Get();
            effect.Show(shape, group.Motion.PositionAt(group.Members.Count).ToWorld(_radius), member.SpawnRotation);
            group.Members.Add(member);
            group.Effects.Add(effect);
            Count++;
        }

        public void Tick(float deltaTime, CylinderPosition player)
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                var group = _groups[g];
                group.Elapsed += deltaTime;
                int count = group.Members.Count;
                float nearest = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    group.Effects[i].SetProgress(SpawnInTimeline.Progress(_profile, group.Elapsed, i, count));
                    nearest = Mathf.Min(nearest, CylinderSpace.SurfaceDistance(group.Motion.PositionAt(i), player, _radius));
                }
                if (!SpawnInTimeline.IsReady(_profile, group.Elapsed, count, nearest)) continue;
                for (int i = 0; i < count; i++) _enemies.Activate(group.Members[i]);
                Remove(g);
            }
        }

        /// <summary>Gives every forming enemy back to the pool. The caller forgets their formations.</summary>
        public void Cancel()
        {
            for (int g = _groups.Count - 1; g >= 0; g--)
            {
                var members = _groups[g].Members;
                for (int i = 0; i < members.Count; i++) _enemies.Release(members[i]);
                Remove(g);
            }
        }

        private void Remove(int index)
        {
            var group = _groups[index];
            _groups.RemoveAt(index);
            Count -= group.Members.Count;
            for (int i = 0; i < group.Effects.Count; i++) _effects.Release(group.Effects[i]);
            group.Members.Clear();
            group.Effects.Clear();
            group.Motion = null;
            _groupPool.Release(group);
        }
    }
}
