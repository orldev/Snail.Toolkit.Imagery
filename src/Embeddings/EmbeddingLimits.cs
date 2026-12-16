namespace Snail.Toolkit.Imagery.Embeddings;

/// <summary>What the server accepts in one batch of pictures or texts to embed, for a caller that checks before it asks.</summary>
/// <remarks>Each picture is held to <see cref="ImageryLimits"/> as well; one past them is refused alone.</remarks>
public static class EmbeddingLimits
{
    /// <summary>The most pictures of one batch.</summary>
    /// <remarks>A picture takes about 22 milliseconds in a batch of any size, so a larger one would only take more memory.</remarks>
    public const int MostPictures = 64;

    /// <summary>The most the files of one batch take together, in bytes.</summary>
    public const int MostBytes = 50_000_000;

    /// <summary>The most texts of one batch.</summary>
    public const int MostTexts = 64;

    /// <summary>The longest text, in characters.</summary>
    public const int MostTextLength = 1000;
}
