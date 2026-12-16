namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>How to embed pictures.</summary>
public sealed record EmbeddingRequest
{
    /// <summary>The name of the model that embeds; the server's default when null.</summary>
    /// <remarks>A caller that keeps vectors names it: the default may change, and vectors of two models do not compare.</remarks>
    public string? Model { get; init; }
}
