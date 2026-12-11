using UnityEngine;

namespace RD42.Audio
{
    /// <summary>One pooled AudioSource plus the playback state the registry tracks for it.</summary>
    internal sealed class Voice
    {
        public readonly int Id;
        public readonly AudioSource Source;

        public int Generation;
        public bool InUse;

        public AudioTrack Track;
        public AudioTag Tags;
        public double StartTime;

        public Transform Follow;
        public bool HasFollow;
        public bool Paused;

        public float BaseVolume;
        public float UserVolume = 1f;

        public Fade Fade;
        public bool StopWhenFadeEnds;

        public Voice(int id, AudioSource source)
        {
            Id = id;
            Source = source;
        }

        public float FadeMultiplier => Fade?.Value ?? 1f;

        public void ApplyVolume() => Source.volume = BaseVolume * UserVolume * FadeMultiplier;
    }
}
