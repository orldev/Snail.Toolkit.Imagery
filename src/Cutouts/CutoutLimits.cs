namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>What the server accepts for a cutout, for a caller that checks before it asks.</summary>
public static class CutoutLimits
{
    /// <summary>The largest file of a picture, in bytes.</summary>
    public const int MostBytes = 50_000_000;

    /// <summary>The most pixels of a picture.</summary>
    public const int MostPixels = 50_000_000;

    /// <summary>The shortest side of a picture, in pixels.</summary>
    public const int LeastSide = 16;

    /// <summary>The most boxes of one cutout.</summary>
    public const int MostBoxes = 16;
}
