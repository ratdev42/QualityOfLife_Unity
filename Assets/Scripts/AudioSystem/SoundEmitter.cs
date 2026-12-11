using System.Collections.Generic;
using RD42.Utils;
using UnityEngine;

namespace RD42.Audio
{
    public enum EmitterSource { Track, Tags }

    public enum PlayOn { None, Start, Enable, TriggerEnter, CollisionEnter, Interaction }

    /// <summary>
    /// Drop on any object that makes a sound. Plays a track (or a random track matching tags)
    /// through the SoundManager, on a built-in trigger or from UnityEvents, Animation Events and code.
    /// </summary>
    public sealed class SoundEmitter : InjectedMonoBehaviour, IInteractable
    {
        [SerializeField] private EmitterSource source = EmitterSource.Track;
        [SerializeField] private AudioTrack track;
        [SerializeField] private AudioTag tags;
        [SerializeField] private TagMatch match = TagMatch.All;

        [SerializeField] private PlayOn playOn = PlayOn.None;
        [Tooltip("Layers allowed to fire TriggerEnter / CollisionEnter.")]
        [SerializeField] private LayerMask triggerLayers = ~0;

        [Tooltip("Loops follow this object; one-shots spawn at its position.")]
        [SerializeField] private bool attachToTransform = true;
        [SerializeField] private bool overrideSpatial;
        [SerializeField] private SpatialSettings spatialOverride = SpatialSettings.Default;

        [Tooltip("Stop this emitter's loops (with a short fade) when it is disabled or destroyed.")]
        [SerializeField] private bool stopOnDisable = true;

        private readonly List<AudioHandle> handles = new();
        private CustomLogger logger;
        private bool reportedMissingManager;

        private CustomLogger Logger => logger ??= new CustomLogger(this, "SoundEmitter", Color.cyan);

        private Transform Follow => attachToTransform ? transform : null;

        private SpatialSettings? Spatial => overrideSpatial ? spatialOverride : null;

        private void Start()
        {
            if (playOn == PlayOn.Start) Play();
        }

        private void OnEnable()
        {
            if (playOn == PlayOn.Enable) Play();
        }

        private void OnDisable()
        {
            if (!stopOnDisable) return;

            SoundManager manager = SoundManager.Instance;
            if (manager == null) return; // application quitting: the manager may already be gone

            for (int i = handles.Count - 1; i >= 0; i--)
            {
                AudioTrack playing = handles[i].Track;
                if (playing != null && playing.kind == TrackKind.Loop)
                {
                    handles[i].Stop(manager.DefaultFadeOut);
                    handles.RemoveAt(i);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (playOn == PlayOn.TriggerEnter && InLayers(other.gameObject)) Play();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (playOn == PlayOn.CollisionEnter && InLayers(collision.gameObject)) Play();
        }

        public void OnInteraction()
        {
            if (playOn == PlayOn.Interaction) Play();
        }

        /// <summary>Plays the configured track, or a random track matching the configured tags.</summary>
        public void Play()
        {
            if (source == EmitterSource.Track)
            {
                PlayTrack(track);
                return;
            }

            SoundManager manager = Manager();
            if (manager != null) Keep(manager.PlayByTags(tags, match, transform.position, Follow, Spatial));
        }

        /// <summary>Plays a specific track from this emitter. Works as an Animation Event (Object parameter).</summary>
        public void PlayTrack(AudioTrack trackToPlay)
        {
            SoundManager manager = Manager();
            if (manager != null) Keep(manager.Play(trackToPlay, transform.position, Follow, Spatial));
        }

        /// <summary>Stops only the sounds this emitter started. Music is not affected.</summary>
        public void Stop(float fadeOut = 0f)
        {
            foreach (AudioHandle handle in handles) handle.Stop(fadeOut);
            handles.Clear();
        }

        private void Keep(AudioHandle handle)
        {
            handles.RemoveAll(h => !h.IsValid);

            AudioTrack playing = handle.Track;
            if (playing != null && playing.kind != TrackKind.Music) handles.Add(handle);
        }

        private SoundManager Manager()
        {
            SoundManager manager = SoundManager.Instance;
            if (manager == null && !reportedMissingManager)
            {
                Logger.Error("No SoundManager in the scene; this emitter cannot play.");
                reportedMissingManager = true;
            }
            return manager;
        }

        private bool InLayers(GameObject other) => (triggerLayers.value & (1 << other.layer)) != 0;

        private void OnValidate()
        {
            spatialOverride.Validate();

            if (source == EmitterSource.Track && track == null) Logger.Warning("No track assigned.");
            if (source == EmitterSource.Tags && tags == AudioTag.None) Logger.Warning("No tags selected.");

            if (playOn != PlayOn.TriggerEnter && playOn != PlayOn.CollisionEnter) return;

            Collider[] colliders = GetComponents<Collider>();
            if (colliders.Length == 0)
            {
                Logger.Warning($"PlayOn {playOn} needs a Collider on this object.");
                return;
            }

            bool hasTrigger = System.Array.Exists(colliders, c => c.isTrigger);
            bool hasSolid = System.Array.Exists(colliders, c => !c.isTrigger);
            if (playOn == PlayOn.TriggerEnter && !hasTrigger) Logger.Warning("PlayOn TriggerEnter needs a Collider with Is Trigger enabled.");
            if (playOn == PlayOn.CollisionEnter && !hasSolid) Logger.Warning("PlayOn CollisionEnter needs a Collider without Is Trigger.");
        }

        private void OnDrawGizmosSelected()
        {
            SpatialSettings? spatial = overrideSpatial
                ? spatialOverride
                : source == EmitterSource.Track && track != null ? track.spatial : null;

            if (spatial is not { spatialBlend: > 0f } s) return;

            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.9f);
            Gizmos.DrawWireSphere(transform.position, s.minDistance);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, s.maxDistance);
        }
    }
}
