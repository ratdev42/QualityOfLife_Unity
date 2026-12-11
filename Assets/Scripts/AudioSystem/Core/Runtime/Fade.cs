using UnityEngine;

namespace RD42.Audio
{
    /// <summary>Linear fade of a volume multiplier from one value to another.</summary>
    public sealed class Fade
    {
        private readonly float from;
        private readonly float to;
        private readonly float duration;
        private float elapsed;

        public Fade(float from, float to, float duration)
        {
            this.from = from;
            this.to = to;
            this.duration = duration;
        }

        public bool IsComplete => duration <= 0f || elapsed >= duration;

        public float Value => IsComplete ? to : Mathf.Lerp(from, to, elapsed / duration);

        public float Tick(float deltaTime)
        {
            elapsed += deltaTime;
            return Value;
        }
    }
}
