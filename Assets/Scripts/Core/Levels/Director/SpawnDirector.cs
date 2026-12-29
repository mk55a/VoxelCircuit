using System;
using UnityEngine;

namespace CylinderShooter.Core
{
    /// <summary>What the director is doing right now. An enum, not a sentence, so nothing is built every frame.</summary>
    public enum DirectorState
    {
        /// <summary>No stage is running.</summary>
        Idle,
        /// <summary>The player has no ship right now: nothing spawns and nothing is saved up.</summary>
        PlayerGone,
        /// <summary>The stage's time is up and it waits for a clear: no more buying.</summary>
        StoppedBuying,
        /// <summary>No enemy is switched on with a weight, formations and a cost in this level.</summary>
        NothingEnabled,
        /// <summary>Every enemy is at a limit; waiting for some to die.</summary>
        StageFull,
        /// <summary>Even the smallest group costs more than the credit cap. A setup mistake.</summary>
        TooExpensive,
        /// <summary>Has a plan and is earning credits for it.</summary>
        Saving,
        /// <summary>Can afford the plan, waiting for the gap between groups.</summary>
        CoolingDown,
        /// <summary>Can afford the plan, but the spawner found no free place this frame.</summary>
        NoPlace,
        /// <summary>A group just spawned.</summary>
        Spawned,
        /// <summary>The player is still busy with the running situation; the next one comes when it is nearly cleared.</summary>
        Watching
    }

    /// <summary>
    /// The spawn director. Each frame of a stage it earns credits (faster on a hot streak), keeps one plan for the next
    /// group, saves until it can afford it, waits out the cooldown, and asks the gate and the spawner to bring it in. A
    /// plan that takes longer than the stage's patience is shrunk to what is affordable, or replaced. The designer sets
    /// the pressure (credits) and the enemies; this decides what, how many, where and when.
    /// A stage that lists situations is played differently: whole situations, one after another, each made as strong as
    /// the credits allow, the next one arriving as the last one is being cleared.
    /// </summary>
    public sealed class SpawnDirector : IDisposable
    {
        private readonly LevelRunner _run;
        private readonly IEnemySpawner _spawner;
        private readonly SpawnGate _gate;
        private readonly IEnemyCensus _census;
        private readonly IDirectorSettings _level;
        private readonly IRandomSource _random;
        private readonly IPlayerWatch _player;
        private readonly IKillFeed _kills;
        private readonly LaneTracker _lanes;
        private readonly GroupPlanner _planner = new GroupPlanner();
        private readonly CreditWallet _wallet = new CreditWallet();
        private readonly DifficultyStage _stageInMode = new DifficultyStage();
        private readonly SituationRunner _situations;
        private float _now;
        private float _cooldownLeft;

        public SpawnDirector(LevelRunner run, IEnemySpawner spawner, SpawnGate gate, IEnemyCensus census,
            IDirectorSettings level, IRandomSource random, LaneTracker lanes, IPlayerWatch player = null,
            IKillFeed kills = null, IDifficultySettings difficulty = null)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _spawner = spawner ?? throw new ArgumentNullException(nameof(spawner));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _census = census ?? throw new ArgumentNullException(nameof(census));
            _level = level ?? throw new ArgumentNullException(nameof(level));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _lanes = lanes ?? throw new ArgumentNullException(nameof(lanes));
            _player = player;
            _kills = kills;
            Difficulty = difficulty;
            _situations = new SituationRunner(_planner);
            _run.StageStarted += HandleStageStarted;
            _run.StageEnded += HandleStageEnded;
            _run.RunEnded += HandleRunEnded;
            if (_player != null) _player.Hit += HandleHit;
            if (_kills != null) _kills.KilledByPlayer += HandleKill;
        }

        /// <summary>A group came in: enemy, formation, count, cost.</summary>
        public event Action<GroupPlan> GroupSpawned;

        /// <summary>A situation begins; its groups follow.</summary>
        public event Action<SituationPlan> SituationStarted;

        /// <summary>A plan was given up because it can never spawn, with the reason.</summary>
        public event Action<string> GroupDropped;

        public DirectorState State { get; private set; }
        public float Credits => _wallet.Credits;
        public GroupPlan Plan { get; } = new GroupPlan();
        public LaneTracker Lanes => _lanes;
        public StreakMeter Streak { get; } = new StreakMeter();

        /// <summary>Who is alive, and what each enemy costs here: together, how tense it is.</summary>
        public IEnemyCensus Census => _census;
        public ICostTable Costs => _level.Costs;

        /// <summary>The running situation, how much of it is cleared, and the one waited for.</summary>
        public SituationRunner Situations => _situations;

        /// <summary>The running stage sends situations, not single groups.</summary>
        public bool UsesSituations => PlaysSituations(Stage);

        /// <summary>The mode being played. Null = the stages exactly as designed.</summary>
        public IDifficultySettings Difficulty { get; }

        /// <summary>The running stage as this mode plays it: what the director really works with. Null when none runs.</summary>
        public IStageSettings Stage => _stageInMode.View(_run.CurrentStage?.Settings, Difficulty);

        /// <summary>The streak is on: the player kills most of what this stage sends.</summary>
        public bool IsHot => Stage is { StreakCounts: true } && Streak.IsHot(StreakGoal);

        /// <summary>
        /// Credits' worth of recent kills that make a streak now: a share of what the stage supplies in the same time.
        /// Follows the stage's pressure, so every stage can have a streak, not only the busiest.
        /// </summary>
        public float StreakGoal => Income * _level.StreakWindow * _level.StreakShare;
        public float CooldownLeft => Mathf.Max(0f, _cooldownLeft);
        public int MaxEnemiesAlive => _level.MaxEnemiesAlive;

        /// <summary>Credits per second right now, as designed: without the streak bonus.</summary>
        public float Income
        {
            get
            {
                var stage = _run.CurrentStage;
                return stage != null ? StagePressure.Income(Stage, stage.Progress) : 0f;
            }
        }

        /// <summary>Credits per second right now, with the streak bonus.</summary>
        public float EarnRate => Income * (IsHot ? Mathf.Max(0f, _level.StreakBonus) : 1f);

        /// <summary>The last spawn refusal or failure (null after a success). Built only when something goes wrong.</summary>
        public string LastProblem { get; private set; }

        /// <summary>Debugging: stop earning credits.</summary>
        public bool FreezeCredits { get; set; }

        public void Tick(float deltaTime)
        {
            deltaTime = Mathf.Max(0f, deltaTime);
            _now += deltaTime;
            Streak.Tick(deltaTime, _level.StreakWindow);
            if (_player != null) _lanes.Tick(deltaTime, _player.Height, _level.LaneMemory);

            var stageRunner = _run.CurrentStage;
            if (stageRunner == null || stageRunner.IsComplete)
            {
                State = DirectorState.Idle;
                return;
            }
            // Not even saving: otherwise the new ship would be met by everything that was held back.
            if (_player != null && !_player.IsPresent)
            {
                // The new ship starts with a new situation, not with the rest of the one that killed the old one.
                if (_situations.Current.HasNext) DropSituation();
                State = DirectorState.PlayerGone;
                return;
            }
            var stage = Stage;
            _cooldownLeft -= deltaTime;
            if (!FreezeCredits) _wallet.Earn(EarnRate * deltaTime, stage.CreditCap);

            if (stage.EndMode != StageEndMode.TimeUp && stageRunner.Elapsed >= stage.Duration)
            {
                State = DirectorState.StoppedBuying;
                Plan.Clear();
                _situations.Current.Clear();
                return;
            }

            // One started by hand is also finished in a stage without situations.
            if (PlaysSituations(stage) || _situations.Current.HasNext)
            {
                RunSituations(stage, StagePressure.At(stage, stageRunner.Progress), deltaTime);
                return;
            }

            if (!Plan.IsSet && !MakePlan(stage)) return;
            Plan.Age += deltaTime;
            if (Plan.Age > stage.Patience && !TryBeQuicker(stage)) return;

            if (!_wallet.CanAfford(Plan.Cost))
            {
                State = DirectorState.Saving;
                return;
            }
            if (_cooldownLeft > 0f)
            {
                State = DirectorState.CoolingDown;
                return;
            }
            Spawn(stage, false);
        }

        /// <summary>Debugging: spawn the current plan now, ignoring credits and the cooldown (limits still apply).</summary>
        public bool SpawnPlanNow()
        {
            var stage = Stage;
            if (stage == null) return false;
            if (PlaysSituations(stage))
            {
                _situations.MakeDue();
                return true;
            }
            if (!Plan.IsSet && !MakePlan(stage)) return false;
            return Spawn(stage, true);
        }

        /// <summary>Debugging: forget the plan and pick again.</summary>
        public void NewPlan()
        {
            var stage = Stage;
            Plan.Clear();
            if (PlaysSituations(stage)) DropSituation();
            else if (stage != null) MakePlan(stage);
        }

        /// <summary>
        /// Debugging: play one situation now, free and at full strength, with the running stage's enemies. Returns null
        /// on success, otherwise why not.
        /// </summary>
        public string PlaySituation(ISituation situation)
        {
            var stage = Stage;
            if (stage == null) return "no stage is running";
            if (situation == null) return "choose a situation";
            if (_level.SituationRules == null) return "this level has no Situation Rules";
            Plan.Clear();
            var failure = _situations.Planner.TryPlan(_situations.Current, stage, _level, _census, _lanes, _random, _now,
                0f, 1f, 0f, situation);
            if (failure == PlanFailure.None)
            {
                _situations.Begin(true);
                _cooldownLeft = 0f;
                SituationStarted?.Invoke(_situations.Current);
                return null;
            }
            return failure == PlanFailure.NothingEnabled ? "this stage has no enemy switched on for it" :
                failure == PlanFailure.NoRoom ? "its enemies are at their limit" : "its Full Credits are too low for any group";
        }

        /// <summary>Debugging: add credits (never over the cap).</summary>
        public void GiveCredits(float amount)
        {
            var stage = Stage;
            _wallet.Earn(amount, stage?.CreditCap ?? 0f);
        }

        /// <summary>
        /// Debugging: spawn a chosen group now, free, just off-screen in the player's lane. Returns null on success,
        /// otherwise why not.
        /// </summary>
        public string SpawnGroup(IEnemyType enemy, IFormationOption formation, int count, bool ignoreStageList)
        {
            var stage = Stage;
            if (stage == null) return "no stage is running";
            if (enemy == null || formation == null || count < 1) return "choose an enemy, a formation and a count";
            int lane = _player != null ? _lanes.LaneOf(_player.Height) : 1;
            int side = _random.Value() < 0.5f ? 1 : -1;
            var request = new SpawnRequest(enemy, formation, count, null, _lanes.CenterOf(lane), side);
            _gate.SetContext(stage, ignoreStageList);
            var outcome = _spawner.TrySpawn(request, _gate);
            _gate.ClearContext();
            LastProblem = outcome.Status == SpawnStatus.Spawned ? null : $"{enemy.DisplayName}: {outcome.Reason}";
            return LastProblem;
        }

        public void Dispose()
        {
            _run.StageStarted -= HandleStageStarted;
            _run.StageEnded -= HandleStageEnded;
            _run.RunEnded -= HandleRunEnded;
            if (_player != null) _player.Hit -= HandleHit;
            if (_kills != null) _kills.KilledByPlayer -= HandleKill;
        }

        private bool PlaysSituations(IStageSettings stage) =>
            stage?.Situations != null && stage.Situations.Count > 0 && _level.SituationRules != null;

        private void DropSituation()
        {
            Plan.Clear();
            _situations.Reset();
        }

        private void RunSituations(IStageSettings stage, float pressure, float deltaTime)
        {
            var rules = _level.SituationRules;
            float tension = TensionOf(stage);
            _situations.Tick(deltaTime, tension);
            if (_situations.Current.HasNext)
            {
                SendNextGroup(stage, rules, deltaTime);
                return;
            }
            float walletFull = stage.CreditCap > 0f ? _wallet.Credits / stage.CreditCap : 0f;
            if (!_situations.IsDue(rules, pressure, walletFull))
            {
                State = DirectorState.Watching;
                return;
            }
            if (!_situations.MayChoose(rules, _wallet.Credits, pressure, tension))
            {
                State = DirectorState.Saving;
                return;
            }
            var failure = _situations.Planner.TryPlan(_situations.Current, stage, _level, _census, _lanes, _random, _now,
                _wallet.Credits, pressure, tension);
            switch (failure)
            {
                case PlanFailure.None:
                    _situations.Begin(false);
                    _cooldownLeft = 0f;
                    SituationStarted?.Invoke(_situations.Current);
                    SendNextGroup(stage, rules, 0f);
                    break;
                case PlanFailure.TooExpensive:
                    _situations.WaitForCredits();
                    State = DirectorState.Saving;
                    break;
                case PlanFailure.NothingEnabled: State = DirectorState.NothingEnabled; break;
                default: State = DirectorState.StageFull; break;
            }
        }

        private void SendNextGroup(IStageSettings stage, ISituationRules rules, float deltaTime)
        {
            if (_cooldownLeft > 0f)
            {
                State = DirectorState.CoolingDown;
                return;
            }
            if (!Plan.IsSet) Plan.CopyFrom(_situations.Current.Next);
            Plan.Age += deltaTime;
            float cost = Plan.Cost;
            bool sent = Spawn(stage, _situations.IsFree);
            if (sent) _cooldownLeft = Mathf.Max(0f, rules.GroupGap);
            // No place for it for a while: the others go first, and after a second try the situation goes on without it.
            else if (Plan.IsSet && Plan.Age > rules.GroupPatience)
            {
                Plan.Clear();
                if (_situations.Current.PostponeNext()) return;
            }
            if (!Plan.IsSet) _situations.Handled(sent ? cost : 0f);
        }

        /// <summary>Cost of the stage's enemies that are alive.</summary>
        private float TensionOf(IStageSettings stage)
        {
            float tension = 0f;
            var rows = stage.Enemies;
            for (int i = 0; i < rows.Count; i++)
                if (rows[i]?.Enemy != null && _level.Costs != null && _level.Costs.TryGetCost(rows[i].Enemy, out float cost))
                    tension += cost * _census.AliveOf(rows[i].Enemy);
            return tension;
        }

        private bool MakePlan(IStageSettings stage)
        {
            var failure = _planner.TryPlan(Plan, stage, _level, _census, _lanes, _player?.FacingSign ?? 1f, _random, _now);
            switch (failure)
            {
                case PlanFailure.None: return true;
                case PlanFailure.NothingEnabled: State = DirectorState.NothingEnabled; return false;
                case PlanFailure.TooExpensive: State = DirectorState.TooExpensive; return false;
                default: State = DirectorState.StageFull; return false;
            }
        }

        /// <summary>
        /// Patience ran out: buy a smaller group now if one is affordable and fits, otherwise pick again (maybe
        /// something cheaper). False when there is nothing to buy this frame.
        /// </summary>
        private bool TryBeQuicker(IStageSettings stage)
        {
            int affordable = Plan.CostEach > 0f ? Mathf.FloorToInt(_wallet.Credits / Plan.CostEach + 1e-4f) : 0;
            var row = StageEnemies.Find(stage, Plan.Enemy);
            int room = row != null ? GroupPlanner.Room(row, stage, _level, _census) : 0;
            int count = Mathf.Min(Plan.Count, Mathf.Min(affordable, room));
            if (count >= Plan.MinCount)
            {
                Plan.Shrink(count);
                return true;
            }
            Plan.Clear();
            return MakePlan(stage);
        }

        private bool Spawn(IStageSettings stage, bool free)
        {
            // Ask the gate first: a refusal here costs no string building, which matters when it repeats every frame.
            _gate.SetContext(stage, false);
            var verdict = _gate.Approve(Plan.Enemy, Plan.Count);
            if (verdict != SpawnVerdict.Approved)
            {
                _gate.ClearContext();
                if (verdict == SpawnVerdict.NotInStage || verdict == SpawnVerdict.NoEnemyType)
                {
                    Drop(SpawnGate.Describe(verdict, Plan.Enemy, Plan.Count));
                    return false;
                }
                State = DirectorState.StageFull;
                return false;
            }

            var request = new SpawnRequest(Plan.Enemy, Plan.Formation, Plan.Count, Plan.Entry,
                _lanes.CenterOf(Plan.Lane), Plan.ScreenSide);
            var outcome = _spawner.TrySpawn(request, _gate);
            _gate.ClearContext();
            switch (outcome.Status)
            {
                case SpawnStatus.Spawned:
                    if (!free) _wallet.Spend(Plan.Cost);
                    _planner.Remember(Plan, _now, _level.SideMemory);
                    _cooldownLeft = stage.Cooldown;
                    State = DirectorState.Spawned;
                    LastProblem = null;
                    GroupSpawned?.Invoke(Plan);
                    Plan.Clear();
                    return true;
                case SpawnStatus.NoRoom:
                    State = DirectorState.NoPlace;
                    return false;
                default:
                    if (outcome.IsFull)
                    {
                        State = DirectorState.StageFull;
                        return false;
                    }
                    Drop($"{Plan.Enemy.DisplayName}: {outcome.Reason}");
                    return false;
            }
        }

        private void Drop(string reason)
        {
            LastProblem = reason;
            Plan.Clear();
            GroupDropped?.Invoke(reason);
        }

        private void HandleStageStarted(StageInfo info)
        {
            var stage = Stage;
            _wallet.Reset(stage?.StartingCredits ?? 0f);
            // Otherwise a peak's streak would fill the rest that follows it.
            if (stage is { StreakCounts: false }) Streak.Clear();
            DropSituation();
            _cooldownLeft = 0f;
            LastProblem = null;
        }

        private void HandleStageEnded(StageInfo info, EndReason reason)
        {
            DropSituation();
            State = DirectorState.Idle;
        }

        private void HandleRunEnded(EndReason reason)
        {
            DropSituation();
            State = DirectorState.Idle;
            _wallet.Reset(0f);
            Streak.Clear();
        }

        private void HandleKill(IEnemyType enemy)
        {
            if (Stage is { StreakCounts: true } && _level.Costs != null && _level.Costs.TryGetCost(enemy, out float cost))
                Streak.Kill(cost);
        }

        private void HandleHit() => Streak.Hit();
    }
}
