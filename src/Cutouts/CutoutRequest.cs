namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>What to cut out of a picture.</summary>
/// <remarks>
/// Two requests with equal members over the same picture ask for the same cutout: the server answers the second one sent
/// under the same id with the cutout it already has, and refuses a different one. A property with a default is set and not
/// init, for the reason <see cref="Drawings.DrawingRequest"/> gives.
/// </remarks>
public sealed record CutoutRequest
{
    /// <summary>The boxes around the things to cut out, one silhouette each, at most <see cref="CutoutLimits.MaxBoxes"/>; the subject of the picture when empty.</summary>
    public IReadOnlyList<Box> Boxes { get; set; } = [];

    /// <summary>The name of the model that finds the silhouettes; the server's default for boxes or for the subject when null.</summary>
    public string? Model { get; init; }

    /// <summary>Whether somebody waits for it or it may take its time.</summary>
    public Urgency Urgency { get; set; } = Urgency.Normal;
}
