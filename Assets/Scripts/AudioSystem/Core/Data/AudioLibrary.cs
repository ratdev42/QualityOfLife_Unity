using System.Collections.Generic;
using UnityEngine;

namespace RD42.Audio
{
    /// <summary>Every AudioTrack in the project, used for tag-based selection.</summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "RD42/Audio/Library")]
    public class AudioLibrary : ScriptableObject
    {
        public List<AudioTrack> tracks = new();

        public IReadOnlyList<AudioTrack> FindByTags(AudioTag mask, TagMatch match)
        {
            List<AudioTrack> result = new();
            if (tracks == null) return result;

            foreach (AudioTrack track in tracks)
            {
                if (track != null && TagQuery.Matches(track.tags, mask, match))
                {
                    result.Add(track);
                }
            }
            return result;
        }
    }
}
