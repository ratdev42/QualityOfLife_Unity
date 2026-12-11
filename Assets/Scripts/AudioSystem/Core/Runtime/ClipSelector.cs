using System.Collections.Generic;
using UnityEngine;

namespace RD42.Audio
{
    public static class ClipSelector
    {
        /// <summary>Index of the next clip to play, or -1 when there is no non-null clip.</summary>
        public static int Next(AudioClip[] clips, ClipSelection mode, int lastIndex, System.Random rng)
        {
            if (clips == null) return -1;

            List<int> valid = new(clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null) valid.Add(i);
            }
            if (valid.Count == 0) return -1;

            switch (mode)
            {
                case ClipSelection.Sequential:
                    for (int step = 1; step <= clips.Length; step++)
                    {
                        int candidate = ((lastIndex + step) % clips.Length + clips.Length) % clips.Length;
                        if (clips[candidate] != null) return candidate;
                    }
                    return valid[0];

                case ClipSelection.RandomNoRepeat:
                    if (valid.Count >= 2) valid.Remove(lastIndex);
                    return valid[rng.Next(valid.Count)];

                default:
                    return valid[rng.Next(valid.Count)];
            }
        }
    }
}
