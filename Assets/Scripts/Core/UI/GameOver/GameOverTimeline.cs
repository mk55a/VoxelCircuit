using System;
using UnityEngine;

namespace CylinderShooter.Core.UI
{
    /// <summary>When each part of the game over screen comes in: x = seconds after it opens, y = how many seconds it takes.</summary>
    public interface IGameOverTiming
    {
        Vector2 CameraMove { get; }
        Vector2 Title { get; }
        Vector2 Ship { get; }
        Vector2 Score { get; }
        Vector2 Best { get; }
        Vector2 Choices { get; }

        /// <summary>The game behind the screen slows down to a stop.</summary>
        Vector2 Freeze { get; }
    }

    /// <summary>
    /// The game over screen as a timeline: the camera moves away, then the title, the ship, the counting score, the best
    /// score and the choices come in. It only reports how far each part is (0 to 1, eased); the screen draws it.
    /// </summary>
    public sealed class GameOverTimeline
    {
        private readonly IGameOverTiming _timing;
        private readonly float _end;
        private float _time;

        public GameOverTimeline(IGameOverTiming timing)
        {
            _timing = timing ?? throw new ArgumentNullException(nameof(timing));
            foreach (var part in new[] { timing.CameraMove, timing.Title, timing.Ship, timing.Score, timing.Best, timing.Choices, timing.Freeze })
                _end = Math.Max(_end, part.x + part.y);
        }

        public float Camera => InOut(Part(_timing.CameraMove));
        public float Title => Out(Part(_timing.Title));
        public float Ship => Out(Part(_timing.Ship));
        public float Best => Out(Part(_timing.Best));
        public float Choices => Out(Part(_timing.Choices));

        /// <summary>The score's label is there as soon as it starts counting.</summary>
        public float ScoreVisible => Math.Min(1f, Part(_timing.Score) * 5f);

        /// <summary>Speed of the game behind the screen: 1 = normal, 0 = stopped.</summary>
        public float GameSpeed => 1f - Part(_timing.Freeze);

        /// <summary>Everything is in: the player can choose.</summary>
        public bool IsDone => _time >= _end;

        public void Tick(float deltaTime) => _time += Math.Max(0f, deltaTime);

        /// <summary>Jumps to the end (the player is in a hurry).</summary>
        public void Skip() => _time = Math.Max(_time, _end);

        /// <summary>The score to show while it counts up, in tens like the HUD.</summary>
        public long CountedScore(long score)
        {
            float part = Part(_timing.Score);
            return part >= 1f ? score : (long)(score * (double)Out(part)) / 10 * 10;
        }

        private float Part(Vector2 part) =>
            part.y <= 0f ? (_time >= part.x ? 1f : 0f) : Mathf.Clamp01((_time - part.x) / part.y);

        private static float Out(float t) => 1f - (1f - t) * (1f - t) * (1f - t);

        private static float InOut(float t) =>
            t < 0.5f ? 4f * t * t * t : 1f - (float)Math.Pow(-2f * t + 2f, 3) / 2f;
    }
}
