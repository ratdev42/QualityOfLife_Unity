namespace RD42.Audio
{
    /// <summary>Decides how a track is routed: pooled one-shot, pooled loop, or the Music channel.</summary>
    public enum TrackKind { OneShot, Loop, Music }

    /// <summary>How the next clip is picked from a track's clip list.</summary>
    public enum ClipSelection { Random, RandomNoRepeat, Sequential }

    /// <summary>Any: at least one tag in the mask. All: every tag in the mask.</summary>
    public enum TagMatch { Any, All }
}
