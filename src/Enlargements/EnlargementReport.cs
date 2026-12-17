namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>An enlargement as the server knows it.</summary>
public sealed record EnlargementReport : WorkReport
{
    /// <summary>Where it stands.</summary>
    public required EnlargementState State { get; init; }

    /// <summary>Width of the larger picture in pixels, the right way up.</summary>
    /// <remarks>An even number: a side that would be odd is a pixel shorter.</remarks>
    public required int Width { get; init; }

    /// <summary>Height of the larger picture in pixels, an even number as <see cref="Width"/> is.</summary>
    public required int Height { get; init; }

    internal override bool IsFinished => State is not (EnlargementState.Waiting or EnlargementState.Enlarging);

    internal override bool HasPictures => State == EnlargementState.Enlarged;
}
