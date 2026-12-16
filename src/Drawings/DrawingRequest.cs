using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>What to draw, and how: from words alone, or from photos and words about them.</summary>
/// <remarks>
/// Two requests with equal members ask for the same pictures: the server answers the second one sent under the same id
/// with the drawing it already has, and refuses a different one. The properties with a default are set and not init: the
/// generated JSON writes nothing over the default of an init property whose field is left out.
/// </remarks>
public sealed record DrawingRequest
{
    /// <summary>The picture in words, at most <see cref="DrawingLimits.MostPromptLength"/> characters.</summary>
    public required string Prompt { get; init; }

    /// <summary>The name of the model that draws; the server's default when null.</summary>
    public string? Model { get; init; }

    /// <summary>Width in pixels: a multiple of <see cref="DrawingLimits.SideStep"/> from <see cref="DrawingLimits.LeastSide"/> to <see cref="DrawingLimits.MostSide"/>; the server's choice when null.</summary>
    /// <remarks>
    /// From words alone a side left out is <see cref="DrawingLimits.UsualSide"/>. From photos the picture keeps the shape of the first
    /// one: at about a million pixels when both sides are left out, and from the side that is given when one is.
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Width { get; init; }

    /// <summary>Height in pixels, within the same limits as <see cref="Width"/> and chosen in the same way when null.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Height { get; init; }

    /// <summary>The seeds to draw from, one picture each; one picture from a seed the server picks when empty.</summary>
    /// <remarks>The same seed, prompt, photos, size, steps and model draw the same picture again.</remarks>
    public IReadOnlyList<int> Seeds { get; set; } = [];

    /// <summary>Steps of the model; the model's own number when null.</summary>
    public int? Steps { get; init; }

    /// <summary>Whether somebody waits for the pictures or they may take their time.</summary>
    public Urgency Urgency { get; set; } = Urgency.Normal;
}
