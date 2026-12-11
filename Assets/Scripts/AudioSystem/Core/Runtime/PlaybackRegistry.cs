using System.Collections.Generic;
using UnityEngine;

namespace RD42.Audio
{
    public enum PlayResult { Ok, NullTrack, NoPlayableClip, OnCooldown }

    /// <summary>
    /// Owns every active voice: routing by track kind, voice stealing, cooldowns, fades,
    /// follow targets, tag-based bulk operations and the back-end of AudioHandle.
    /// </summary>
    public sealed class PlaybackRegistry
    {
        private sealed class TrackState
        {
            public int LastIndex = -1;
            public double LastPlayTime = double.NegativeInfinity;
        }

        private readonly AudioSourcePool pool;
        private readonly MusicChannel music;
        private readonly System.Random rng;
        private readonly List<Voice> active = new();
        private readonly Dictionary<AudioTrack, TrackState> states = new();
        private bool isShutdown;

        public PlaybackRegistry(AudioSourcePool pool, MusicChannel music, System.Random rng)
        {
            this.pool = pool;
            this.music = music;
            this.rng = rng;
        }

        /// <summary>Registry clock: the sum of all Tick deltas.</summary>
        public double Now { get; private set; }

        /// <summary>Pooled voices currently in use (music not included).</summary>
        public int ActiveVoiceCount => active.Count;

        public AudioHandle Play(AudioTrack track, Vector3 position, Transform follow, SpatialSettings? spatialOverride, out PlayResult result)
        {
            if (track == null) return Fail(PlayResult.NullTrack, out result);
            if (track.kind == TrackKind.Music) return PlayMusic(track, track.crossfadeDuration, out result);
            if (!track.HasPlayableClip) return Fail(PlayResult.NoPlayableClip, out result);

            TrackState state = StateOf(track);
            if (Now - state.LastPlayTime < track.cooldown) return Fail(PlayResult.OnCooldown, out result);

            Voice voice = Acquire(track);
            state.LastIndex = ClipSelector.Next(track.clips, track.clipSelection, state.LastIndex, rng);
            state.LastPlayTime = Now;

            Configure(voice, track, track.clips[state.LastIndex], spatialOverride ?? track.spatial, position, follow);
            active.Add(voice);
            voice.Source.Play();

            result = PlayResult.Ok;
            return new AudioHandle(this, voice.Id, voice.Generation);
        }

        public AudioHandle PlayMusic(AudioTrack track, float crossfade, out PlayResult result)
        {
            if (track == null) return Fail(PlayResult.NullTrack, out result);
            if (!track.HasPlayableClip) return Fail(PlayResult.NoPlayableClip, out result);

            if (track != music.Current)
            {
                TrackState state = StateOf(track);
                state.LastIndex = ClipSelector.Next(track.clips, track.clipSelection, state.LastIndex, rng);
                float volume = Mathf.Clamp01(AudioMath.Vary(track.volume, track.volumeVariance, rng));
                music.Play(track, track.clips[state.LastIndex], volume, crossfade);
            }

            result = PlayResult.Ok;
            return new AudioHandle(this, MusicChannel.VoiceId, music.Generation);
        }

        public int StopByTags(AudioTag mask, TagMatch match, float fadeOut)
        {
            int count = 0;
            foreach (Voice voice in Matching(mask, match))
            {
                StopVoice(voice, fadeOut);
                count++;
            }
            if (MusicMatches(mask, match))
            {
                music.Stop(fadeOut);
                count++;
            }
            return count;
        }

        public int PauseByTags(AudioTag mask, TagMatch match)
        {
            int count = 0;
            foreach (Voice voice in Matching(mask, match))
            {
                PauseVoice(voice);
                count++;
            }
            if (MusicMatches(mask, match))
            {
                music.Pause();
                count++;
            }
            return count;
        }

        public int ResumeByTags(AudioTag mask, TagMatch match)
        {
            int count = 0;
            foreach (Voice voice in Matching(mask, match))
            {
                ResumeVoice(voice);
                count++;
            }
            if (MusicMatches(mask, match))
            {
                music.Resume();
                count++;
            }
            return count;
        }

        public int SetVolumeByTags(AudioTag mask, TagMatch match, float volume01)
        {
            int count = 0;
            foreach (Voice voice in Matching(mask, match))
            {
                SetVoiceVolume(voice, volume01);
                count++;
            }
            if (MusicMatches(mask, match))
            {
                music.SetUserVolume(volume01);
                count++;
            }
            return count;
        }

        public void Tick(float deltaTime)
        {
            if (isShutdown) return;
            Now += deltaTime;
            music.Tick(deltaTime);

            for (int i = active.Count - 1; i >= 0; i--)
            {
                Voice voice = active[i];

                if (voice.HasFollow)
                {
                    if (voice.Follow != null) voice.Source.transform.position = voice.Follow.position;
                    else
                    {
                        // Follow target destroyed: keep the last position.
                        voice.HasFollow = false;
                        voice.Follow = null;
                    }
                }

                if (voice.Fade != null && !voice.Paused) voice.Fade.Tick(deltaTime);
                voice.ApplyVolume();

                bool fadedOut = voice.StopWhenFadeEnds && voice.Fade != null && voice.Fade.IsComplete;
                bool listenerPaused = AudioListener.pause && !voice.Source.ignoreListenerPause;
                bool finished = !voice.Source.loop && !voice.Paused && !listenerPaused && !voice.Source.isPlaying;
                if (fadedOut || finished) Release(voice);
            }
        }

        /// <summary>
        /// Called when the owning manager is destroyed: every handle goes stale so later calls are
        /// no-ops instead of touching destroyed AudioSources.
        /// </summary>
        public void Shutdown()
        {
            foreach (Voice voice in active) pool.Return(voice);
            active.Clear();
            music.Shutdown();
            isShutdown = true;
        }

        // ----- AudioHandle back-end -----

        internal bool IsAlive(int voiceId, int generation)
            => voiceId == MusicChannel.VoiceId ? MusicAlive(generation) : Find(voiceId, generation) != null;

        internal bool IsPlaying(int voiceId, int generation)
        {
            if (voiceId == MusicChannel.VoiceId) return MusicAlive(generation) && !music.IsPaused;
            Voice voice = Find(voiceId, generation);
            return voice != null && !voice.Paused;
        }

        internal AudioTrack TrackOf(int voiceId, int generation)
        {
            if (voiceId == MusicChannel.VoiceId) return MusicAlive(generation) ? music.Current : null;
            return Find(voiceId, generation)?.Track;
        }

        internal void Stop(int voiceId, int generation, float fadeOut)
        {
            if (voiceId == MusicChannel.VoiceId)
            {
                if (MusicAlive(generation)) music.Stop(fadeOut);
                return;
            }
            Voice voice = Find(voiceId, generation);
            if (voice != null) StopVoice(voice, fadeOut);
        }

        internal void Pause(int voiceId, int generation)
        {
            if (voiceId == MusicChannel.VoiceId)
            {
                if (MusicAlive(generation)) music.Pause();
                return;
            }
            Voice voice = Find(voiceId, generation);
            if (voice != null) PauseVoice(voice);
        }

        internal void Resume(int voiceId, int generation)
        {
            if (voiceId == MusicChannel.VoiceId)
            {
                if (MusicAlive(generation)) music.Resume();
                return;
            }
            Voice voice = Find(voiceId, generation);
            if (voice != null) ResumeVoice(voice);
        }

        internal void SetVolume(int voiceId, int generation, float volume01)
        {
            if (voiceId == MusicChannel.VoiceId)
            {
                if (MusicAlive(generation)) music.SetUserVolume(volume01);
                return;
            }
            Voice voice = Find(voiceId, generation);
            if (voice != null) SetVoiceVolume(voice, volume01);
        }

        // ----- internals -----

        private static AudioHandle Fail(PlayResult reason, out PlayResult result)
        {
            result = reason;
            return AudioHandle.Invalid;
        }

        private TrackState StateOf(AudioTrack track)
        {
            if (!states.TryGetValue(track, out TrackState state))
            {
                state = new TrackState();
                states[track] = state;
            }
            return state;
        }

        private Voice Acquire(AudioTrack track)
        {
            if (track.maxInstances > 0)
            {
                List<Voice> sameTrack = active.FindAll(v => v.Track == track);
                if (sameTrack.Count >= track.maxInstances) Release(VoiceStealing.PickVictim(sameTrack));
            }

            Voice voice = pool.TryTake();
            if (voice == null)
            {
                Release(VoiceStealing.PickVictim(active));
                voice = pool.TryTake();
            }
            return voice;
        }

        private void Configure(Voice voice, AudioTrack track, AudioClip clip, SpatialSettings spatial, Vector3 position, Transform follow)
        {
            AudioSource source = voice.Source;
            source.clip = clip;
            source.outputAudioMixerGroup = track.mixerGroup;
            source.loop = track.kind == TrackKind.Loop;
            source.pitch = Mathf.Clamp(AudioMath.Vary(track.pitch, track.pitchVariance, rng), 0.1f, 3f);
            source.spatialBlend = spatial.spatialBlend;
            source.minDistance = spatial.minDistance;
            source.maxDistance = spatial.maxDistance;
            source.rolloffMode = spatial.rolloff;
            source.transform.position = follow != null ? follow.position : position;

            voice.Track = track;
            voice.Tags = track.tags;
            voice.StartTime = Now;
            voice.Follow = follow;
            voice.HasFollow = follow != null;
            voice.Paused = false;
            voice.UserVolume = 1f;
            voice.Fade = null;
            voice.StopWhenFadeEnds = false;
            voice.BaseVolume = Mathf.Clamp01(AudioMath.Vary(track.volume, track.volumeVariance, rng));
            voice.ApplyVolume();
        }

        private List<Voice> Matching(AudioTag mask, TagMatch match)
            => active.FindAll(v => TagQuery.Matches(v.Tags, mask, match));

        private bool MusicMatches(AudioTag mask, TagMatch match)
            => music.Current != null && TagQuery.Matches(music.Current.tags, mask, match);

        private bool MusicAlive(int generation)
            => music.Current != null && generation == music.Generation;

        private Voice Find(int voiceId, int generation)
        {
            foreach (Voice voice in active)
            {
                if (voice.Id == voiceId) return voice.Generation == generation ? voice : null;
            }
            return null;
        }

        private void StopVoice(Voice voice, float fadeOut)
        {
            if (fadeOut <= 0f || voice.Paused)
            {
                // A paused voice's fade never advances, so it would never finish: release it now.
                Release(voice);
                return;
            }
            voice.Fade = new Fade(voice.FadeMultiplier, 0f, fadeOut);
            voice.StopWhenFadeEnds = true;
        }

        private static void PauseVoice(Voice voice)
        {
            if (voice.Paused) return;
            voice.Source.Pause();
            voice.Paused = true;
        }

        private static void ResumeVoice(Voice voice)
        {
            if (!voice.Paused) return;
            voice.Source.UnPause();
            voice.Paused = false;
        }

        private static void SetVoiceVolume(Voice voice, float volume01)
        {
            voice.UserVolume = Mathf.Clamp01(volume01);
            voice.ApplyVolume();
        }

        private void Release(Voice voice)
        {
            active.Remove(voice);
            pool.Return(voice);
        }
    }
}
