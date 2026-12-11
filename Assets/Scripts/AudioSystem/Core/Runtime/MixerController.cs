using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace RD42.Audio
{
    /// <summary>Linear 0–1 volumes on exposed mixer parameters (persisted) and snapshot transitions.</summary>
    public sealed class MixerController
    {
        public const string KeyPrefix = "RD42.Audio.Volume.";

        private readonly AudioMixer mixer;
        private readonly IVolumeStore store;

        public MixerController(AudioMixer mixer, IVolumeStore store)
        {
            this.mixer = mixer;
            this.store = store;
        }

        public bool HasMixer => mixer != null;

        /// <summary>Always persists the clamped value. Returns false when there is no mixer or the parameter is unknown.</summary>
        public bool SetVolume(string parameter, float linear01)
        {
            float value = Mathf.Clamp01(linear01);
            store.Set(KeyPrefix + parameter, value);
            return Apply(parameter, value);
        }

        /// <summary>The stored linear volume, or 1 when nothing is stored.</summary>
        public float GetVolume(string parameter)
            => store.TryGet(KeyPrefix + parameter, out float value) ? value : 1f;

        /// <summary>Pushes stored volumes to the mixer. Returns the parameters that could not be applied.</summary>
        public IReadOnlyList<string> ApplySavedVolumes(IEnumerable<string> parameters)
        {
            List<string> failed = new();
            if (parameters == null) return failed;

            foreach (string parameter in parameters)
            {
                if (!Apply(parameter, GetVolume(parameter))) failed.Add(parameter);
            }
            return failed;
        }

        public bool TransitionToSnapshot(string snapshotName, float seconds)
        {
            if (mixer == null) return false;

            AudioMixerSnapshot snapshot = mixer.FindSnapshot(snapshotName);
            if (snapshot == null) return false;

            snapshot.TransitionTo(Mathf.Max(0f, seconds));
            return true;
        }

        public void Save() => store.Save();

        private bool Apply(string parameter, float linear01)
            => mixer != null && mixer.SetFloat(parameter, AudioMath.LinearToDb(linear01));
    }
}
