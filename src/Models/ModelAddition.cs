namespace Snail.Toolkit.Imagery.Models;

/// <summary>A model of Hugging Face to put on the list of the server.</summary>
public sealed record ModelAddition
{
    /// <summary>Its repository there, as owner/name.</summary>
    public required string Repository { get; init; }

    /// <summary>What it is for: <see cref="ModelPurpose.Drawing"/> or <see cref="ModelPurpose.Editing"/>; when null, what the model does, and drawing for one that does both.</summary>
    public ModelPurpose? Purpose { get; init; }

    /// <summary>The model it was made from, when it is one the drawing program does not know by itself; what its page on Hugging Face says when null.</summary>
    public string? BaseModel { get; init; }
}
