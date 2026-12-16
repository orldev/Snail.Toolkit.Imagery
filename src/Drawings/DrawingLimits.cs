using Snail.Toolkit.Imagery.Cutouts;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>What the server accepts in a <see cref="DrawingRequest"/>, for a caller that checks before it asks.</summary>
public static class DrawingLimits
{
    /// <summary>The longest prompt, in characters.</summary>
    public const int MostPromptLength = 8000;

    /// <summary>The shortest side of a picture, in pixels.</summary>
    public const int LeastSide = 256;

    /// <summary>The longest side of a picture, in pixels.</summary>
    public const int MostSide = 2048;

    /// <summary>The side of a picture drawn from words alone when none is given, in pixels.</summary>
    public const int UsualSide = 1024;

    /// <summary>What both sides are a multiple of, in pixels.</summary>
    public const int SideStep = 16;

    /// <summary>The most pictures of one drawing.</summary>
    public const int MostSeeds = 8;

    /// <summary>The most photos one drawing begins with.</summary>
    /// <remarks>Each within <see cref="CutoutLimits.MostBytes"/>, <see cref="CutoutLimits.MostPixels"/> and <see cref="CutoutLimits.LeastSide"/>, as a picture to cut out of is.</remarks>
    public const int MostPhotos = 3;

    /// <summary>The most steps of a model.</summary>
    public const int MostSteps = 50;

    /// <summary>The longest the server holds a question open while a drawing is unfinished.</summary>
    public static TimeSpan MostWait { get; } = TimeSpan.FromSeconds(50);
}
