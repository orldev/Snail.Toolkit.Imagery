namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>What the server accepts in a <see cref="DrawingRequest"/>, for a caller that checks before it asks.</summary>
public static class DrawingLimits
{
    /// <summary>The longest prompt, in characters.</summary>
    public const int MaxPromptLength = 8000;

    /// <summary>The shortest side of a picture, in pixels.</summary>
    public const int MinSide = 256;

    /// <summary>The longest side of a picture, in pixels.</summary>
    public const int MaxSide = 2048;

    /// <summary>The side of a picture drawn from words alone when none is given, in pixels.</summary>
    public const int DefaultSide = 1024;

    /// <summary>What both sides are a multiple of, in pixels.</summary>
    public const int SideStep = 16;

    /// <summary>The most pictures of one drawing.</summary>
    public const int MaxSeeds = 8;

    /// <summary>The most photos one drawing begins with.</summary>
    /// <remarks>Each is held to <see cref="ImageryLimits"/>.</remarks>
    public const int MaxPhotos = 3;

    /// <summary>The most steps of a model.</summary>
    public const int MaxSteps = 50;
}
