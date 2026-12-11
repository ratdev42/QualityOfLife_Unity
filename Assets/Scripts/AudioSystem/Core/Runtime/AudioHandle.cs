namespace RD42.Audio
{
    /// <summary>
    /// Lightweight reference to one playing sound. Goes stale as soon as the sound ends or its
    /// voice is reused; every member of a stale or invalid handle is a safe no-op.
    /// </summary>
    public readonly struct AudioHandle
    {
        private readonly PlaybackRegistry registry;
        private readonly int voiceId;
        private readonly int generation;

        internal AudioHandle(PlaybackRegistry registry, int voiceId, int generation)
        {
            this.registry = registry;
            this.voiceId = voiceId;
            this.generation = generation;
        }

        public static AudioHandle Invalid => new(null, -1, 0);

        public bool IsValid => registry != null && registry.IsAlive(voiceId, generation);

        public bool IsPlaying => registry != null && registry.IsPlaying(voiceId, generation);

        /// <summary>The track this handle plays, or null when the handle is stale or invalid.</summary>
        public AudioTrack Track => registry?.TrackOf(voiceId, generation);

        public void Stop(float fadeOut = 0f) => registry?.Stop(voiceId, generation, fadeOut);

        public void Pause() => registry?.Pause(voiceId, generation);

        public void Resume() => registry?.Resume(voiceId, generation);

        public void SetVolume(float volume01) => registry?.SetVolume(voiceId, generation, volume01);
    }
}
