namespace RD42.Audio
{
    /// <summary>Where mixer volumes are persisted. Runtime uses PlayerPrefs; tests use memory.</summary>
    public interface IVolumeStore
    {
        bool TryGet(string key, out float value);
        void Set(string key, float value);
        void Save();
    }
}
