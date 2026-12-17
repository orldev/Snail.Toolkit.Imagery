namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>A cutout as the server knows it.</summary>
/// <remarks>A property with a default is set and not init, for the reason <see cref="Drawings.DrawingRequest"/> gives.</remarks>
public sealed record CutoutReport : WorkReport
{
    /// <summary>Where it stands.</summary>
    public required CutoutState State { get; init; }

    /// <summary>Width of the picture in pixels, the right way up; every silhouette has the same.</summary>
    public required int Width { get; init; }

    /// <summary>Height of the picture in pixels, the right way up; every silhouette has the same.</summary>
    public required int Height { get; init; }

    /// <summary>What was found; empty until it is cut, and afterwards when the picture shows nothing to cut out.</summary>
    public IReadOnlyList<Silhouette> Silhouettes { get; set; } = [];

    internal override bool IsFinished => State is not (CutoutState.Waiting or CutoutState.Cutting);

    internal override bool HasPictures => Silhouettes.Count > 0;
}
