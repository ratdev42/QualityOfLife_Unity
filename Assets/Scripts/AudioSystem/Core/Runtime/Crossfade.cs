using UnityEngine;

namespace RD42.Audio
{
    /// <summary>Equal-power crossfade: outgoing follows cos, incoming follows sin, so loudness doesn't dip mid-fade.</summary>
    public sealed class Crossfade
    {
        private readonly float startOut;
        private readonly float targetIn;
        private readonly float startIn;
        private readonly float duration;
        private float elapsed;

        public Crossfade(float startOut, float targetIn, float duration, float startIn = 0f)
        {
            this.startOut = startOut;
            this.targetIn = targetIn;
            this.startIn = startIn;
            this.duration = duration;
        }

        public bool IsComplete => duration <= 0f || elapsed >= duration;

        private float Progress => IsComplete ? 1f : Mathf.Clamp01(elapsed / duration);

        public float Outgoing => IsComplete ? 0f : startOut * Mathf.Cos(Progress * Mathf.PI * 0.5f);

        public float Incoming => IsComplete ? targetIn : startIn + (targetIn - startIn) * Mathf.Sin(Progress * Mathf.PI * 0.5f);

        public void Tick(float deltaTime) => elapsed += deltaTime;
    }
}
