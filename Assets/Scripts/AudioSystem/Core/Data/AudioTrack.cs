using UnityEngine;
using UnityEngine.Audio;

namespace RD42.Audio
{
    /// <summary>One designer-authored sound: clips, tags, routing and playback settings.</summary>
    [CreateAssetMenu(fileName = "NewAudioTrack", menuName = "RD42/Audio/Track")]
    public class AudioTrack : ScriptableObject
    {
        [Header("Content")]
        public AudioClip[] clips = new AudioClip[0];
        public ClipSelection clipSelection = ClipSelection.RandomNoRepeat;

        [Header("Routing")]
        public AudioTag tags;
        public AudioMixerGroup mixerGroup;
        public TrackKind kind = TrackKind.OneShot;

        [Header("Playback")]
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.5f)] public float volumeVariance;
        [Range(0.1f, 3f)] public float pitch = 1f;
        [Range(0f, 0.5f)] public float pitchVariance;

        [Header("Spatial")]
        public SpatialSettings spatial = SpatialSettings.Default;

        [Header("Music")]
        [Tooltip("Seconds. Only used when kind is Music.")]
        [Min(0f)] public float crossfadeDuration = 1.5f;

        [Header("Limits (ignored for Music)")]
        [Tooltip("0 = unlimited. When full, the oldest instance of this track is cut.")]
        [Min(0)] public int maxInstances;
        [Tooltip("Minimum seconds between two plays of this track.")]
        [Min(0f)] public float cooldown;

        public bool HasPlayableClip
        {
            get
            {
                if (clips == null) return false;
                foreach (AudioClip clip in clips)
                {
                    if (clip != null) return true;
                }
                return false;
            }
        }

        private void OnValidate()
        {
            spatial.Validate();

            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning($"AudioTrack '{name}' has no clips.", this);
            }
            else if (System.Array.Exists(clips, clip => clip == null))
            {
                Debug.LogWarning($"AudioTrack '{name}' has empty clip slots.", this);
            }

            if (mixerGroup == null)
            {
                Debug.LogWarning($"AudioTrack '{name}' has no mixer group; it will play on the default output.", this);
            }
        }
    }
}
