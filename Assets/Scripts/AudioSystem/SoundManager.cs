using System.Collections.Generic;
using RD42.Utils;
using UnityEngine;

namespace RD42.Audio
{
    /// <summary>
    /// The one entry point for gameplay code. Builds the Core services from a SoundManagerConfig,
    /// ticks them with unscaled time, and logs every failure Core reports.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before emitters, so PlayOn.Enable/Start find the instance
    public sealed class SoundManager : Singleton<SoundManager>
    {
        [SerializeField] private SoundManagerConfig config;

        private CustomLogger logger;
        private System.Random rng;
        private MusicChannel music;
        private PlaybackRegistry registry;
        private MixerController mixer;
        private bool ready;

        public float DefaultFadeOut => config != null ? config.defaultFadeOut : 0f;

        public AudioTrack CurrentMusic => ready ? music.Current : null;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return; // duplicate: Singleton already destroyed this component

            logger = new CustomLogger(this, "SoundManager", Color.green);

            if (config == null)
            {
                logger.Error("No SoundManagerConfig assigned; audio is disabled.");
                enabled = false;
                return;
            }

            rng = new System.Random();
            AudioSourcePool pool = new(transform, config.poolSize, config.maxVoices);
            music = new MusicChannel(transform, config.musicMixerGroup);
            registry = new PlaybackRegistry(pool, music, rng);
            mixer = new MixerController(config.mixer, new PlayerPrefsVolumeStore());
            ready = true;

            if (config.library == null) logger.Error("Config has no AudioLibrary; tag-based playback will not work.");
            if (config.mixer == null) logger.Error("Config has no AudioMixer; volume and snapshot calls will not work.");
        }

        private void Start()
        {
            // AudioMixer.SetFloat is ignored during Awake, so saved volumes are applied here.
            if (!ready || !mixer.HasMixer) return;

            foreach (string parameter in mixer.ApplySavedVolumes(config.volumeParameters))
            {
                logger.Warning($"Mixer parameter '{parameter}' is not exposed on '{config.mixer.name}'.");
            }
        }

        private void Update()
        {
            if (ready) registry.Tick(Time.unscaledDeltaTime);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && ready) mixer.Save();
        }

        private void OnApplicationQuit()
        {
            if (ready) mixer.Save();
        }

        private void OnDestroy()
        {
            // Handles held elsewhere must go stale, not touch this object's destroyed sources.
            if (ready) registry.Shutdown();
            ready = false;
        }

        // ----- Playback -----

        public AudioHandle Play(AudioTrack track, Vector3 position = default, Transform follow = null,
                                SpatialSettings? spatialOverride = null)
        {
            if (!ready) return AudioHandle.Invalid;

            AudioHandle handle = registry.Play(track, position, follow, spatialOverride, out PlayResult result);
            Report(result, track);
            return handle;
        }

        public AudioHandle PlayByTags(AudioTag tags, TagMatch match = TagMatch.All,
                                      Vector3 position = default, Transform follow = null,
                                      SpatialSettings? spatialOverride = null)
        {
            if (!ready || !CheckMask(tags, nameof(PlayByTags))) return AudioHandle.Invalid;

            if (config.library == null)
            {
                logger.Warning($"PlayByTags({tags}) ignored: no AudioLibrary in the config.");
                return AudioHandle.Invalid;
            }

            IReadOnlyList<AudioTrack> candidates = config.library.FindByTags(tags, match);
            if (candidates.Count == 0)
            {
                logger.Warning($"PlayByTags found no track matching {match} of [{tags}].");
                return AudioHandle.Invalid;
            }

            return Play(candidates[rng.Next(candidates.Count)], position, follow, spatialOverride);
        }

        // ----- Music -----

        public void PlayMusic(AudioTrack track, float? crossfade = null)
        {
            if (!ready) return;

            float seconds = crossfade ?? (track != null ? track.crossfadeDuration : 0f);
            registry.PlayMusic(track, seconds, out PlayResult result);
            Report(result, track);
        }

        public void StopMusic(float? fadeOut = null)
        {
            if (!ready) return;
            music.Stop(fadeOut ?? (music.Current != null ? music.Current.crossfadeDuration : 0f));
        }

        // ----- Bulk control by tag -----

        public void StopByTags(AudioTag tags, TagMatch match = TagMatch.Any, float fadeOut = 0f)
        {
            if (ready && CheckMask(tags, nameof(StopByTags))) registry.StopByTags(tags, match, fadeOut);
        }

        public void PauseByTags(AudioTag tags, TagMatch match = TagMatch.Any)
        {
            if (ready && CheckMask(tags, nameof(PauseByTags))) registry.PauseByTags(tags, match);
        }

        public void ResumeByTags(AudioTag tags, TagMatch match = TagMatch.Any)
        {
            if (ready && CheckMask(tags, nameof(ResumeByTags))) registry.ResumeByTags(tags, match);
        }

        public void SetVolumeByTags(AudioTag tags, float volume01, TagMatch match = TagMatch.Any)
        {
            if (ready && CheckMask(tags, nameof(SetVolumeByTags))) registry.SetVolumeByTags(tags, match, volume01);
        }

        // ----- Mixer -----

        public bool SetVolume(string parameter, float linear01)
        {
            if (!ready) return false;

            bool applied = mixer.SetVolume(parameter, linear01);
            if (!applied)
            {
                logger.Warning(mixer.HasMixer
                    ? $"Mixer parameter '{parameter}' is not exposed; the value was saved but not applied."
                    : $"SetVolume('{parameter}') saved but not applied: no AudioMixer in the config.");
            }
            return applied;
        }

        public float GetVolume(string parameter) => ready ? mixer.GetVolume(parameter) : 1f;

        public bool TransitionToSnapshot(string snapshotName, float seconds)
        {
            if (!ready) return false;

            bool found = mixer.TransitionToSnapshot(snapshotName, seconds);
            if (!found) logger.Warning($"Snapshot '{snapshotName}' not found on the mixer.");
            return found;
        }

        // ----- Logging -----

        private bool CheckMask(AudioTag tags, string caller)
        {
            if (tags != AudioTag.None) return true;
            logger.Warning($"{caller} called with no tags; nothing happens.");
            return false;
        }

        private void Report(PlayResult result, AudioTrack track)
        {
            switch (result)
            {
                case PlayResult.NullTrack:
                    logger.Warning("Play called with a null track.");
                    break;
                case PlayResult.NoPlayableClip:
                    logger.Warning($"Track '{track.name}' has no playable clip.");
                    break;
                // Ok and OnCooldown are expected outcomes and are not logged.
            }
        }
    }
}
