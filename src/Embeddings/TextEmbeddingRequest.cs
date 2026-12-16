namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>Words to turn into vectors that lie near those of the pictures they describe.</summary>
public sealed record TextEmbeddingRequest
{
    /// <summary>1 to <see cref="EmbeddingLimits.MostTexts"/> texts in any language, each with at most <see cref="EmbeddingLimits.MostTextLength"/> characters.</summary>
    /// <remarks>
    /// What a picture shows, such as "a red dress on a white wall". Capital letters make no difference, and the usual model reads the
    /// first 63 pieces of a text, 30 to 50 words, and nothing after them.
    /// </remarks>
    public required IReadOnlyList<string> Texts { get; init; }

    /// <summary>The name of the model that embeds; the server's default when null.</summary>
    /// <remarks>To compare them with vectors of pictures, name the model of <see cref="EmbeddingReport.Model"/> those were made with.</remarks>
    public string? Model { get; init; }
}
