using System.Collections.Generic;

namespace RD42.Audio
{
    internal static class VoiceStealing
    {
        /// <summary>The oldest voice (smallest StartTime, ties to the lowest Id), or null when there are none.</summary>
        public static Voice PickVictim(IEnumerable<Voice> candidates)
        {
            Voice victim = null;
            foreach (Voice voice in candidates)
            {
                if (victim == null
                    || voice.StartTime < victim.StartTime
                    || (voice.StartTime == victim.StartTime && voice.Id < victim.Id))
                {
                    victim = voice;
                }
            }
            return victim;
        }
    }
}
