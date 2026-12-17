using System.Text.Json.Serialization;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;

namespace Snail.Toolkit.Imagery;

/// <summary>What the server tells of work of any kind that waits in its line: a <see cref="DrawingReport"/>, a <see cref="CutoutReport"/> or an <see cref="EnlargementReport"/>.</summary>
/// <remarks>The names the server sends are stated where they differ, so a property can be renamed here and nothing changes for it.</remarks>
public abstract record WorkReport
{
    /// <summary>The id the client gave it.</summary>
    public required Guid Id { get; init; }

    /// <summary>How many works of every kind come before it; 0 unless it waits.</summary>
    [JsonPropertyName("ahead")]
    public int QueuedAhead { get; init; }

    /// <summary>The name of the model that does it.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights it was done with; null until it is done.</summary>
    public string? Revision { get; init; }

    /// <summary>The program that ran the model and its version; null until it is done.</summary>
    public string? Engine { get; init; }

    /// <summary>Whether somebody waits for it.</summary>
    public required Urgency Urgency { get; init; }

    /// <summary>When the server accepted it.</summary>
    [JsonPropertyName("askedAt")]
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When it was begun the last time; null while it waits.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>When it finished; null until then.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>When the server forgets it and deletes its files; null until it finishes.</summary>
    [JsonPropertyName("keptUntil")]
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Why nothing came of it; null unless it failed.</summary>
    public ImageryError? Failure { get; init; }

    /// <summary>Whether this report is the last one.</summary>
    internal abstract bool IsFinished { get; }

    /// <summary>Whether it ended with pictures, so that a history has something to keep.</summary>
    internal abstract bool HasPictures { get; }
}
