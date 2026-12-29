using System.Collections.Generic;

namespace CylinderShooter.Core
{
    /// <summary>
    /// One situation, filled in: its groups in the order they are sent. Reused, with its groups, so planning makes no garbage.
    /// </summary>
    public sealed class SituationPlan
    {
        private readonly List<GroupPlan> _pool = new List<GroupPlan>();
        private readonly List<GroupPlan> _order = new List<GroupPlan>();
        private int _used;
        private int _postponed;

        public ISituation Situation { get; private set; }

        /// <summary>Every group, in the order it is sent.</summary>
        public IReadOnlyList<GroupPlan> Groups => _order;

        /// <summary>Groups already sent, or left out because there was no place.</summary>
        public int Handled { get; private set; }

        public bool HasNext => Handled < _order.Count;
        public GroupPlan Next => HasNext ? _order[Handled] : null;
        public float Cost => CostFrom(-1) + CostFrom(1);

        /// <summary>1 = as strong as this situation gets.</summary>
        public float Strength => Situation != null && Situation.FullCredits > 0f ? Cost / Situation.FullCredits : 0f;

        public void Begin(ISituation situation)
        {
            Clear();
            Situation = situation;
        }

        public void Clear()
        {
            Situation = null;
            _order.Clear();
            _used = 0;
            _postponed = 0;
            Handled = 0;
        }

        public void MarkHandled() => Handled++;

        /// <summary>
        /// Sends the next group after all the others, because there is no place for it now. Once per group: false when
        /// only groups that had their second chance are left.
        /// </summary>
        public bool PostponeNext()
        {
            if (Handled + _postponed >= _order.Count) return false;
            var group = _order[Handled];
            _order.RemoveAt(Handled);
            _order.Add(group);
            _postponed++;
            return true;
        }

        /// <summary>A group to fill in. It is sent after the ones added before, until <see cref="Alternate"/>.</summary>
        public GroupPlan Add()
        {
            if (_used == _pool.Count) _pool.Add(new GroupPlan());
            var group = _pool[_used++];
            _order.Add(group);
            return group;
        }

        /// <summary>Credits' worth of enemies from one side (-1 left, +1 right).</summary>
        public float CostFrom(int side)
        {
            float cost = 0f;
            for (int i = 0; i < _order.Count; i++)
                if (_order[i].ScreenSide == side) cost += _order[i].Cost;
            return cost;
        }

        public int CountOf(IEnemyType enemy)
        {
            int count = 0;
            for (int i = 0; i < _order.Count; i++)
                if (enemy == null || ReferenceEquals(_order[i].Enemy, enemy)) count += _order[i].Count;
            return count;
        }

        /// <summary>Sends left and right in turns, so an attack from both sides really comes from both at once.</summary>
        public void Alternate()
        {
            for (int i = 1; i < _order.Count; i++)
            {
                int wanted = -_order[i - 1].ScreenSide;
                for (int j = i; j < _order.Count; j++)
                {
                    if (_order[j].ScreenSide != wanted) continue;
                    var group = _order[j];
                    _order.RemoveAt(j);
                    _order.Insert(i, group);
                    break;
                }
            }
        }
    }
}
