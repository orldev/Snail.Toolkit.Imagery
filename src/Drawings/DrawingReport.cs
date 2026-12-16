namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>A drawing as the server knows it.</summary>
/// <remarks>A property with a default is set and not init, for the reason <see cref="DrawingRequest"/> gives.</remarks>
public sealed record DrawingReport
{
    /// <summary>The id the client gave it.</summary>
    public required Guid Id { get; init; }

    /// <summary>Where it stands.</summary>
    public required DrawingState State { get; init; }

    /// <summary>How many drawings and cutouts come before it; 0 unless it waits.</summary>
    public int Ahead { get; init; }

    /// <summary>The name of the model that draws it.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights it was drawn with; null until it is drawn.</summary>
    public string? Revision { get; init; }

    /// <summary>The program that drew it and its version; null until it is drawn.</summary>
    public string? Engine { get; init; }

    /// <summary>Steps of the model.</summary>
    public required int Steps { get; init; }

    /// <summary>Whether somebody waits for it.</summary>
    public required Urgency Urgency { get; init; }

    /// <summary>When the server accepted it.</summary>
    public required DateTimeOffset AskedAt { get; init; }

    /// <summary>When drawing began the last time; null while it waits.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>When it finished; null until then.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>When the server forgets it and deletes its pictures; null until it finishes.</summary>
    public DateTimeOffset? KeptUntil { get; init; }

    /// <summary>Why there are no pictures; null unless it failed.</summary>
    public ImageryRefusal? Failure { get; init; }

    /// <summary>The pictures; empty until it is drawn.</summary>
    public IReadOnlyList<DrawnPicture> Pictures { get; set; } = [];
}
