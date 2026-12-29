using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>
    /// Keeps situations coming: knows the running one and when the next is due. "Nearly cleared" is measured in credits
    /// killed since the situation arrived, not in enemies left, so something old the player leaves alive (a Lancer) can't
    /// hold up everything after it.
    /// </summary>
    public sealed class SituationRunner
    {
        private const float LeastPressure = 0.1f;

        private float _sent;
        private float _tensionWhenSent;
        private float _waited;
        private bool _finishedSending;

        public SituationRunner(GroupPlanner groups) => Planner = new SituationPlanner(groups);

        public SituationPlanner Planner { get; }
        public SituationPlan Current { get; } = new SituationPlan();

        /// <summary>Started by hand: costs nothing.</summary>
        public bool IsFree { get; private set; }

        /// <summary>Seconds since the last group of the running situation was sent.</summary>
        public float Age { get; private set; }

        /// <summary>0 to 1: how much of the running situation has been destroyed.</summary>
        public float Cleared { get; private set; }

        public void Reset()
        {
            Current.Clear();
            Planner.Reset();
            MakeDue();
        }

        /// <summary>The next one may come now.</summary>
        public void MakeDue()
        {
            _sent = 0f;
            _waited = float.PositiveInfinity;
            _finishedSending = false;
            Age = 0f;
            Cleared = 1f;
        }

        public void Begin(bool free)
        {
            IsFree = free;
            _sent = 0f;
            _waited = float.PositiveInfinity;
            _finishedSending = false;
            Age = 0f;
            Cleared = 0f;
        }

        /// <summary>One group was dealt with: sent (its cost), or left out (0).</summary>
        public void Handled(float cost)
        {
            _sent += cost;
            Current.MarkHandled();
        }

        /// <param name="tension">Cost of every enemy alive now.</param>
        public void Tick(float deltaTime, float tension)
        {
            _waited += deltaTime;
            if (Current.HasNext) return;
            if (!_finishedSending)
            {
                _finishedSending = true;
                _tensionWhenSent = tension;
            }
            Age += deltaTime;
            Cleared = _sent > 0f ? Mathf.Clamp01((_tensionWhenSent - tension) / _sent) : 1f;
        }

        /// <summary>
        /// Time for the next one: little enough is left, or it has taken long enough. More pressure brings it sooner, and
        /// so does a wallet that is more than half full: that is pressure the designer asked for and the player hasn't met.
        /// </summary>
        /// <param name="walletFull">0 to 1: how full of credits the director is. Full = no waiting at all.</param>
        public bool IsDue(ISituationRules rules, float pressure, float walletFull = 0f)
        {
            if (Current.HasNext) return false;
            pressure = Mathf.Max(LeastPressure, pressure);
            float mayBeLeft = Mathf.Lerp(Mathf.Clamp01(rules.HandOver * pressure), 1f, 2f * walletFull - 1f);
            return 1f - Cleared <= mayBeLeft || Age >= rules.LongestSeconds / pressure;
        }

        /// <summary>
        /// False while waiting for credits for the situation chosen last. After a while it is time to choose again: with
        /// what there is now, another one may be better.
        /// </summary>
        /// <param name="busyWith">Cost of the enemies still alive. With little left, a smaller version is better than waiting.</param>
        public bool MayChoose(ISituationRules rules, float credits, float pressure, float busyWith) =>
            Planner.TooExpensive == null || credits >= Planner.WantedCredits || _waited >= rules.LookAgainSeconds ||
            (credits >= Planner.TooExpensive.SmallestCredits &&
             busyWith <= Mathf.Clamp01(rules.HandOver * pressure) * Planner.WantedCredits);

        public void WaitForCredits() => _waited = 0f;
    }
}
