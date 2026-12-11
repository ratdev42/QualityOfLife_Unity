using System;
using UnityEngine;

namespace RD42.Audio
{
    [Serializable]
    public struct SpatialSettings
    {
        [Tooltip("0 = 2D, 1 = fully 3D")]
        [Range(0f, 1f)] public float spatialBlend;
        [Min(0f)] public float minDistance;
        public float maxDistance;
        public AudioRolloffMode rolloff;

        public static SpatialSettings Default => new()
        {
            spatialBlend = 1f,
            minDistance = 1f,
            maxDistance = 25f,
            rolloff = AudioRolloffMode.Logarithmic,
        };

        public void Validate()
        {
            spatialBlend = Mathf.Clamp01(spatialBlend);
            minDistance = Mathf.Max(0f, minDistance);
            maxDistance = Mathf.Max(maxDistance, minDistance + 0.01f);
        }
    }
}
