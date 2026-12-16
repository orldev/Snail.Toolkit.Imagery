namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>What the server accepts in a <see cref="CutoutRequest"/>, for a caller that checks before it asks.</summary>
/// <remarks>The picture itself is held to <see cref="ImageryLimits"/>.</remarks>
public static class CutoutLimits
{
    /// <summary>The most boxes of one cutout.</summary>
    public const int MostBoxes = 16;
}
