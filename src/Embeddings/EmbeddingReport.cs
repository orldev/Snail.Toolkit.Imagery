namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>The vectors of a batch of pictures or texts and what they were made with.</summary>
/// <remarks>Only vectors of the same <see cref="Model"/> and <see cref="Revision"/> compare: keep both beside the vectors.</remarks>
public sealed record EmbeddingReport
{
    /// <summary>The name of the model that embedded the batch.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights.</summary>
    public required string Revision { get; init; }

    /// <summary>The program that embedded it and its version.</summary>
    public required string Engine { get; init; }

    /// <summary>How many numbers each vector has.</summary>
    public required int Dimensions { get; init; }

    /// <summary>One for each picture or text, in the order they were sent.</summary>
    public IReadOnlyList<Embedding> Embeddings { get; set; } = [];
}
