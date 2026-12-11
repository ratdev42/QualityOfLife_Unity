namespace RD42.Audio
{
    public static class TagQuery
    {
        /// <summary>A None mask never matches, so it can't act as a wildcard.</summary>
        public static bool Matches(AudioTag trackTags, AudioTag mask, TagMatch match)
        {
            if (mask == AudioTag.None) return false;

            return match == TagMatch.All
                ? (trackTags & mask) == mask
                : (trackTags & mask) != 0;
        }
    }
}
