using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>Which part of the picture a thing takes.</summary>
/// <remarks>Silhouettes of neighbouring boxes may overlap. A box with nothing in it has none, and its number is missing. The server writes <paramref name="Confidence"/> as "sureness".</remarks>
/// <param name="Number">The number of its box in the request, from 1; 1 for the subject of the picture.</param>
/// <param name="Coverage">The share of its box it fills, or of the whole picture when there was no box: from 0 to 1.</param>
/// <param name="Confidence">How sure the model is of the outline, from 0 to 1; null when the model does not say.</param>
public sealed record Silhouette(int Number, double Coverage, [property: JsonPropertyName("sureness")] double? Confidence);
