using System.Collections.Generic;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Picks a situation and fills it: which one (the stage's weights, rarely the last one again), how strong (the
    /// stage's pressure, never more than the credits there are), then the enemies and formations that make it that
    /// strong. With few credits it saves only while the screen is busy; when that empties, a smaller version comes now,
    /// because saving up would be a quiet screen.
    /// </summary>
    public sealed class SituationPlanner
    {
        private const float Tolerance = 1e-4f;

        private readonly List<float> _weights = new List<float>();
        private readonly List<float> _picks = new List<float>();
        private readonly List<IFormationOption> _shapes = new List<IFormationOption>();
        private readonly GroupPlanner _groups;
        private ISituation _last;
        private IStageSettings _stage;
        private IDirectorSettings _level;
        private IEnemyCensus _census;
        private LaneTracker _lanes;
        private IRandomSource _random;
        private float _now;

        /// <param name="groups">Shares its memory of recent picks and sides.</param>
        public SituationPlanner(GroupPlanner groups) => _groups = groups;

        /// <summary>The situation that was chosen but isn't affordable yet, or null.</summary>
        public ISituation TooExpensive { get; private set; }

        /// <summary>What <see cref="TooExpensive"/> costs at the strength it was wanted.</summary>
        public float WantedCredits { get; private set; }

        public void Reset()
        {
            _last = null;
            TooExpensive = null;
        }

        /// <param name="credits">What may be spent now.</param>
        /// <param name="pressure">The stage's pressure now: 1 = normal.</param>
        /// <param name="busyWith">Cost of the enemies the player still has to deal with.</param>
        /// <param name="wanted">Only this one, at full strength (debugging). Null = pick one of the stage's.</param>
        public PlanFailure TryPlan(SituationPlan plan, IStageSettings stage, IDirectorSettings level, IEnemyCensus census,
            LaneTracker lanes, IRandomSource random, float now, float credits, float pressure, float busyWith = 0f,
            ISituation wanted = null)
        {
            _stage = stage;
            _level = level;
            _census = census;
            _lanes = lanes;
            _random = random;
            _now = now;
            plan.Clear();
            var rules = level.SituationRules;
            if (rules == null) return PlanFailure.NothingEnabled;

            if (wanted != null)
            {
                var problem = Fill(plan, wanted, wanted.FullCredits, rules);
                if (problem == PlanFailure.None) _last = wanted;
                return problem;
            }

            var rows = stage.Situations;
            _picks.Clear();
            for (int i = 0; i < rows.Count; i++) _picks.Add(ChanceOf(rows[i], rules));
            var failure = PlanFailure.NothingEnabled;
            for (int tries = 0; tries < rows.Count; tries++)
            {
                int pick = WeightedPick.Choose(_picks, random.Value());
                if (pick < 0) break;
                var situation = rows[pick].Situation;
                float roll = Mathf.Lerp(rules.WeakestStrength, 1f, random.Value());
                float full = Mathf.Max(situation.SmallestCredits, situation.FullCredits);
                float strength = Mathf.Lerp(situation.SmallestCredits, full, Mathf.Clamp01(pressure * roll));
                bool wait = credits + Tolerance < situation.SmallestCredits ||
                            (credits + Tolerance < strength && busyWith > Mathf.Clamp01(rules.HandOver * pressure) * strength);
                var problem = wait
                    ? PlanFailure.TooExpensive
                    : Fill(plan, situation, Mathf.Min(strength, credits), rules);
                if (problem == PlanFailure.None)
                {
                    _last = situation;
                    TooExpensive = null;
                    return PlanFailure.None;
                }
                if (problem == PlanFailure.TooExpensive)
                {
                    TooExpensive = situation;
                    WantedCredits = strength;
                    return problem;
                }
                // It can't be made right now (its enemies are off or at their limit): another one may be possible.
                failure = problem == PlanFailure.NoRoom ? problem : failure;
                _picks[pick] = 0f;
            }
            return failure;
        }

        private float ChanceOf(IStageSituation row, ISituationRules rules)
        {
            if (row?.Situation == null || row.Weight <= 0f) return 0f;
            float chance = row.Weight * _groups.Variety.Factor(row.Situation, _now, _level.VarietyDip, _level.VarietyRecovery);
            // Never quite 0, or a stage with one situation would stop.
            return ReferenceEquals(row.Situation, _last) ? chance * Mathf.Max(0.001f, rules.RepeatChance) : chance;
        }

        private PlanFailure Fill(SituationPlan plan, ISituation situation, float credits, ISituationRules rules)
        {
            var failure = CheapestGroup(plan, situation, out float cheapest);
            if (failure != PlanFailure.None) return failure;
            plan.Begin(situation);
            var sides = situation.Sides == SituationSides.Any ? AnySides() : situation.Sides;
            if (sides == SituationSides.Left || sides == SituationSides.Right)
            {
                AddSide(plan, sides == SituationSides.Left ? -1 : 1, credits, rules);
                failure = plan.HasNext ? PlanFailure.None : PlanFailure.TooExpensive;
            }
            else failure = FillBoth(plan, sides, credits, cheapest, rules);

            if (failure != PlanFailure.None) plan.Clear();
            else _groups.Variety.Mark(situation, _now);
            return failure;
        }

        private PlanFailure FillBoth(SituationPlan plan, SituationSides sides, float credits, float cheapest, ISituationRules rules)
        {
            if (credits + Tolerance < 2f * cheapest) return PlanFailure.TooExpensive;
            bool equal = sides == SituationSides.Both;
            int first = equal ? (_random.Value() < 0.5f ? 1 : -1) : sides == SituationSides.LeanLeft ? 1 : -1;
            // The weaker side first: a small share must still buy one group, or it isn't an attack from both sides.
            float share = equal ? 0.5f : 1f - Mathf.Clamp(rules.HeavySide, 0.5f, 1f);
            AddSide(plan, first, Mathf.Max(credits * share, cheapest), rules);
            float spent = plan.CostFrom(first);
            AddSide(plan, -first, equal ? credits * 0.5f : credits - spent, rules);
            // One side may be full of an enemy that is at its limit now.
            if (plan.CostFrom(first) <= 0f || plan.CostFrom(-first) <= 0f) return PlanFailure.NoRoom;
            if (equal) Even(plan);
            else if (plan.CostFrom(-first) <= plan.CostFrom(first)) return PlanFailure.TooExpensive;
            plan.Alternate();
            return PlanFailure.None;
        }

        /// <summary>Takes enemies from the stronger side until the sides are as equal as whole enemies allow.</summary>
        private static void Even(SituationPlan plan)
        {
            for (int i = 0; i < plan.Groups.Count; i++)
            {
                var group = plan.Groups[i];
                float lead = plan.CostFrom(group.ScreenSide) - plan.CostFrom(-group.ScreenSide);
                int step = Mathf.Max(1, group.Formation.CountStep);
                int steps = Mathf.RoundToInt(lead / (step * group.CostEach));
                while (steps > 0 && group.Count - steps * step < group.MinCount) steps--;
                if (steps > 0) group.Shrink(group.Count - steps * step);
            }
        }

        private SituationSides AnySides()
        {
            if (_random.Value() < 1f / 3f) return SituationSides.Both;
            int lighter = _groups.Sides.LighterSide(_now, _level.SideMemory);
            if (lighter == 0 || _random.Value() >= _level.SideBalance) lighter = _random.Value() < 0.5f ? 1 : -1;
            return lighter < 0 ? SituationSides.Left : SituationSides.Right;
        }

        /// <summary>Buys groups for one side until the credits, the places or the enemies run out.</summary>
        private void AddSide(SituationPlan plan, int side, float credits, ISituationRules rules)
        {
            int lanesUsed = 0;
            int groups = Mathf.Max(1, rules.MaxGroupsPerSide);
            for (int g = 0; g < groups; g++)
            {
                var row = PickEnemy(plan, credits, out float costEach, out int most);
                if (row == null) return;
                var shape = PickShape(plan.Situation, row.Enemy, most);
                if (shape == null) return;
                int min = GroupPlanner.MinOf(shape);
                int max = Mathf.Min(MostThatFit(shape), most);
                // The last group takes all it can; the ones before leave something for a mix.
                float size = g == groups - 1 ? 1f : Mathf.Lerp(0.5f, 1f, _random.Value());
                int count = Mathf.RoundToInt(Mathf.Lerp(min, max, size));
                int step = Mathf.Max(1, shape.CountStep);
                if (count - count % step >= min) count -= count % step;

                int lane = PickLane(ref lanesUsed);
                plan.Add().Set(row.Enemy, shape, GroupPlanner.PickEntry(row.Enemy, _random, _weights), count, min, costEach,
                    lane, side);
                credits -= count * costEach;
            }
        }

        private IStageEnemy PickEnemy(SituationPlan plan, float credits, out float costEach, out int most)
        {
            var rows = _stage.Enemies;
            _weights.Clear();
            for (int i = 0; i < rows.Count; i++)
            {
                float chance = 0f;
                if (CanJoin(plan.Situation, rows[i], out float cost) &&
                    SmallestGroup(plan.Situation, rows[i].Enemy) <= Most(plan, rows[i], cost, credits))
                {
                    chance = rows[i].Weight *
                             _groups.Variety.Factor(rows[i].Enemy, _now, _level.VarietyDip, _level.VarietyRecovery);
                    if (plan.CountOf(rows[i].Enemy) > 0) chance *= Mathf.Max(0.05f, _level.VarietyDip);
                }
                _weights.Add(chance);
            }
            int pick = WeightedPick.Choose(_weights, _random.Value());
            costEach = 0f;
            most = 0;
            if (pick < 0) return null;
            _level.Costs.TryGetCost(rows[pick].Enemy, out costEach);
            most = Most(plan, rows[pick], costEach, credits);
            return rows[pick];
        }

        /// <summary>The most of this enemy that both the credits and every limit allow, counting what is planned already.</summary>
        private int Most(SituationPlan plan, IStageEnemy row, float cost, float credits) =>
            Mathf.Min(Mathf.FloorToInt(credits / cost + Tolerance), GroupPlanner.Room(row, _stage, _level, _census,
                plan.CountOf(null), plan.CountOf(row.Enemy)));

        private IFormationOption PickShape(ISituation situation, IEnemyType enemy, int most)
        {
            CollectShapes(situation, enemy);
            _weights.Clear();
            for (int i = 0; i < _shapes.Count; i++)
                _weights.Add(GroupPlanner.MinOf(_shapes[i]) > most ? 0f : _shapes[i].Weight *
                    _groups.Variety.Factor(_shapes[i], _now, _level.VarietyDip, _level.VarietyRecovery));
            int pick = WeightedPick.Choose(_weights, _random.Value());
            return pick < 0 ? null : _shapes[pick];
        }

        /// <summary>Often where the player likes to fly, but each group of a side at another height while there are any.</summary>
        private int PickLane(ref int used)
        {
            int lane = _random.Value() < Mathf.Clamp01(_stage.LaneFocus)
                ? _lanes.Favourite
                : Mathf.Min(LaneTracker.LaneCount - 1, (int)(_random.Value() * LaneTracker.LaneCount));
            if (used == (1 << LaneTracker.LaneCount) - 1) used = 0;
            while ((used & (1 << lane)) != 0) lane = (lane + 1) % LaneTracker.LaneCount;
            used |= 1 << lane;
            return lane;
        }

        private PlanFailure CheapestGroup(SituationPlan plan, ISituation situation, out float cheapest)
        {
            cheapest = float.MaxValue;
            bool any = false;
            var rows = _stage.Enemies;
            for (int i = 0; i < rows.Count; i++)
            {
                if (!CanJoin(situation, rows[i], out float cost)) continue;
                any = true;
                int smallest = SmallestGroup(situation, rows[i].Enemy);
                if (GroupPlanner.Room(rows[i], _stage, _level, _census) >= smallest)
                    cheapest = Mathf.Min(cheapest, smallest * cost);
            }
            return !any ? PlanFailure.NothingEnabled : cheapest == float.MaxValue ? PlanFailure.NoRoom : PlanFailure.None;
        }

        private bool CanJoin(ISituation situation, IStageEnemy row, out float cost) =>
            GroupPlanner.IsUsable(row, _level, out cost) && (row.Enemy.Jobs & situation.Jobs) != 0 &&
            SmallestGroup(situation, row.Enemy) < int.MaxValue;

        private int SmallestGroup(ISituation situation, IEnemyType enemy)
        {
            CollectShapes(situation, enemy);
            int smallest = int.MaxValue;
            for (int i = 0; i < _shapes.Count; i++) smallest = Mathf.Min(smallest, GroupPlanner.MinOf(_shapes[i]));
            return smallest;
        }

        private void CollectShapes(ISituation situation, IEnemyType enemy)
        {
            _shapes.Clear();
            var own = situation.Shapes;
            for (int i = 0; own != null && i < own.Count; i++)
                if (own[i] != null && ReferenceEquals(own[i].Enemy, enemy)) AddShape(own[i].Formation);
            if (_shapes.Count > 0) return;
            for (int i = 0; i < enemy.Formations.Count; i++) AddShape(enemy.Formations[i]);
        }

        private void AddShape(IFormationOption shape)
        {
            if (shape != null && shape.Weight > 0f && MostThatFit(shape) >= GroupPlanner.MinOf(shape)) _shapes.Add(shape);
        }

        /// <summary>A column of 20 is taller than the arena: as many as fit, so the group isn't lost.</summary>
        private int MostThatFit(IFormationOption shape)
        {
            int count = GroupPlanner.MaxOf(shape);
            while (count > 0 && shape.HeightFor(count) > _lanes.Height + Tolerance) count--;
            return count;
        }
    }
}
