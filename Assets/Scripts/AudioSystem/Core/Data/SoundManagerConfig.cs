using UnityEngine;
using UnityEngine.Audio;

namespace RD42.Audio
{
    [CreateAssetMenu(fileName = "SoundManagerConfig", menuName = "RD42/Audio/Sound Manager Config")]
    public class SoundManagerConfig : ScriptableObject
    {
        public AudioLibrary library;
        public AudioMixer mixer;

        [Tooltip("Exposed mixer parameter names driven by volume sliders.")]
        public string[] volumeParameters = { "MasterVolume", "MusicVolume", "SfxVolume", "UiVolume" };

        [Tooltip("Used by the Music channel when a music track has no mixer group.")]
        public AudioMixerGroup musicMixerGroup;

        [Header("Pool")]
        [Min(0)] public int poolSize = 24;
        [Min(1)] public int maxVoices = 64;

        [Header("Fades")]
        [Tooltip("Seconds. Fade used when a SoundEmitter stops its loops on disable.")]
        [Min(0f)] public float defaultFadeOut = 0.1f;
    }
}
