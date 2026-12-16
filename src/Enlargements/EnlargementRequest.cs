namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>How to enlarge a picture.</summary>
/// <remarks>
/// Two requests with equal members over the same picture ask for the same enlargement: the server answers the second one
/// sent under the same id with the enlargement it already has, and refuses a different one. The properties with a default
/// are set and not init: the generated JSON writes nothing over the default of an init property whose field is left out.
/// </remarks>
public sealed record EnlargementRequest
{
    /// <summary>How many times longer each side becomes, from <see cref="EnlargementLimits.LeastScale"/> to <see cref="EnlargementLimits.MostScale"/> and within <see cref="EnlargementLimits.MostPixels"/>.</summary>
    public int Scale { get; set; } = EnlargementLimits.LeastScale;

    /// <summary>The name of the model that enlarges; the server's default when null.</summary>
    public string? Model { get; init; }

    /// <summary>Whether somebody waits for it or it may take its time.</summary>
    public Urgency Urgency { get; set; } = Urgency.Normal;
}
