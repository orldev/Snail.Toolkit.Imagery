using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Models;

/// <summary>The weights of a model on their way to the server.</summary>
public sealed record ModelInstallation
{
    /// <summary>When it was asked for.</summary>
    [JsonPropertyName("askedAt")]
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>How much of <see cref="ImageryModel.Bytes"/> is on the server's disk already.</summary>
    public required long DoneBytes { get; init; }

    /// <summary>Why it ended without the weights; null while it goes on.</summary>
    public ImageryError? Failure { get; init; }
}
