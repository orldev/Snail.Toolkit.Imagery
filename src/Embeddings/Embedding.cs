namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>What one picture or text of a batch became: its vector, or why it has none.</summary>
public sealed record Embedding
{
    /// <summary>The number of the picture or text in the batch, from 1.</summary>
    public required int Number { get; init; }

    /// <summary>The vector, of length 1 and with <see cref="EmbeddingReport.Dimensions"/> numbers; empty when there is a <see cref="Failure"/>.</summary>
    /// <remarks>
    /// The sum of the products of two vectors' numbers is the cosine between them: the larger it is, the more alike two
    /// pictures are, or the better a text describes a picture. It is set and not init: the generated JSON writes nothing over the
    /// default of an init property whose field is left out.
    /// </remarks>
    public ReadOnlyMemory<float> Vector { get; set; }

    /// <summary>Why there is no vector; null when there is one.</summary>
    public ImageryRefusal? Failure { get; init; }
}
