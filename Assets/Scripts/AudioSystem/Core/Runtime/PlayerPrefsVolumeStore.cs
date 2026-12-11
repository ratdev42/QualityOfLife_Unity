using UnityEngine;

namespace RD42.Audio
{
    public sealed class PlayerPrefsVolumeStore : IVolumeStore
    {
        public bool TryGet(string key, out float value)
        {
            if (PlayerPrefs.HasKey(key))
            {
                value = PlayerPrefs.GetFloat(key);
                return true;
            }
            value = 0f;
            return false;
        }

        public void Set(string key, float value) => PlayerPrefs.SetFloat(key, value);

        public void Save() => PlayerPrefs.Save();
    }
}
