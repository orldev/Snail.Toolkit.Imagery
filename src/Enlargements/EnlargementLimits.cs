namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>What the server accepts in an <see cref="EnlargementRequest"/>, for a caller that checks before it asks.</summary>
/// <remarks>The picture itself is held to <see cref="ImageryLimits"/>.</remarks>
public static class EnlargementLimits
{
    /// <summary>The fewest times larger a side becomes.</summary>
    public const int LeastScale = 2;

    /// <summary>The most times larger a side becomes.</summary>
    public const int MostScale = 4;

    /// <summary>The most pixels of the larger picture: 4096 by 4096, whatever its shape.</summary>
    /// <remarks>Time and memory grow with them: on an M5 Pro with 64 GB this many take 3.5 minutes and 18 GB.</remarks>
    public const int MostPixels = 16_777_216;
}
