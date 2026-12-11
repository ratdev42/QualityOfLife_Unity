using UnityEngine;
using UnityEngine.Audio;

namespace RD42.Audio
{
    /// <summary>
    /// One exclusive music channel built on two 2D looping sources that swap roles on every crossfade.
    /// While a crossfade runs, the active source is incoming and the idle source is outgoing.
    /// </summary>
    public sealed class MusicChannel
    {
        public const int VoiceId = 0;

        private readonly AudioMixerGroup fallbackGroup;
        private AudioSource active;
        private AudioSource idle;
        private AudioTrack activeTrack;
        private AudioTrack idleTrack;
        private float activeLevel;
        private float idleLevel;
        private Crossfade crossfade;

        public MusicChannel(Transform parent, AudioMixerGroup fallbackGroup)
        {
            this.fallbackGroup = fallbackGroup;
            active = CreateSource(parent, "Music_A");
            idle = CreateSource(parent, "Music_B");
        }

        /// <summary>The track playing or fading in. Null when stopped; Stop clears it immediately.</summary>
        public AudioTrack Current { get; private set; }

        /// <summary>Goes up on every accepted Play and on Stop, so old music handles go stale.</summary>
        public int Generation { get; private set; }

        public bool IsPaused { get; private set; }

        public float UserVolume { get; private set; } = 1f;

        internal AudioSource ActiveSource => active;

        internal AudioSource IdleSource => idle;

        /// <summary>Crossfades to the track. Returns false (and does nothing) when it is already the current track.</summary>
        public bool Play(AudioTrack track, AudioClip clip, float volume, float crossfadeSeconds)
        {
            if (track == null || track == Current) return false;

            if (crossfade != null && track == idleTrack && idle.clip != null)
            {
                // The requested track is the one fading out (A→B→A, or replay during a Stop fade):
                // reverse the fade from the current levels instead of cutting and restarting it.
                Swap();
                Current = track;
                Generation++;
                crossfade = new Crossfade(idleLevel, volume, crossfadeSeconds, activeLevel);
                Step(0f);
                return true;
            }

            if (active.clip != null)
            {
                // The source that was fading out is cut; the current one becomes the outgoing source.
                Clear(ref idle, ref idleTrack);
                Swap();
            }
            // Otherwise the active source is empty (nothing playing, or a Stop fade-out is running on idle):
            // reuse it and let the outgoing source continue from its current level.

            active.clip = clip;
            active.outputAudioMixerGroup = track.mixerGroup != null ? track.mixerGroup : fallbackGroup;
            active.pitch = track.pitch;
            activeTrack = track;
            activeLevel = 0f;
            active.Play();
            if (IsPaused) active.Pause();

            Current = track;
            Generation++;
            crossfade = new Crossfade(idleLevel, volume, crossfadeSeconds);
            Step(0f);
            return true;
        }

        /// <summary>Clears Current at once and fades the playing source out.</summary>
        public void Stop(float fadeOut)
        {
            if (Current == null) return;

            Current = null;
            Generation++;

            if (IsPaused)
            {
                // A paused fade would never advance: cut both (silent) sources and unpause the channel.
                Clear(ref active, ref activeTrack);
                Clear(ref idle, ref idleTrack);
                activeLevel = idleLevel = 0f;
                crossfade = null;
                IsPaused = false;
                ApplyVolumes();
                return;
            }

            if (active.clip != null)
            {
                Clear(ref idle, ref idleTrack);
                Swap();
            }
            activeLevel = 0f;
            crossfade = new Crossfade(idleLevel, 0f, fadeOut);
            Step(0f);
        }

        public void Pause()
        {
            IsPaused = true;
            active.Pause();
            idle.Pause();
        }

        public void Resume()
        {
            IsPaused = false;
            active.UnPause();
            idle.UnPause();
        }

        public void SetUserVolume(float volume01)
        {
            UserVolume = Mathf.Clamp01(volume01);
            ApplyVolumes();
        }

        public void Tick(float deltaTime)
        {
            if (IsPaused) return;
            Step(deltaTime);
        }

        /// <summary>Called when the owning manager is destroyed: invalidates handles without touching the (possibly destroyed) sources.</summary>
        public void Shutdown()
        {
            Current = null;
            activeTrack = idleTrack = null;
            crossfade = null;
            Generation++;
        }

        private void Step(float deltaTime)
        {
            if (crossfade != null)
            {
                crossfade.Tick(deltaTime);
                activeLevel = crossfade.Incoming;
                idleLevel = crossfade.Outgoing;

                if (crossfade.IsComplete)
                {
                    Clear(ref idle, ref idleTrack);
                    idleLevel = 0f;
                    crossfade = null;
                }
            }
            ApplyVolumes();
        }

        private void Swap()
        {
            (active, idle) = (idle, active);
            (activeTrack, idleTrack) = (idleTrack, activeTrack);
            (activeLevel, idleLevel) = (idleLevel, activeLevel);
        }

        private void ApplyVolumes()
        {
            active.volume = activeLevel * UserVolume;
            idle.volume = idleLevel * UserVolume;
        }

        private static void Clear(ref AudioSource source, ref AudioTrack track)
        {
            source.Stop();
            source.clip = null;
            track = null;
        }

        private static AudioSource CreateSource(Transform parent, string name)
        {
            GameObject go = new(name);
            go.transform.SetParent(parent, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }
    }
}
