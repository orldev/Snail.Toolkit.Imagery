namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>A cutout as the server knows it.</summary>
/// <remarks>A property with a default is set and not init, for the reason <see cref="CutoutRequest"/> gives.</remarks>
public sealed record CutoutReport
{
    /// <summary>The id the client gave it.</summary>
    public required Guid Id { get; init; }

    /// <summary>Where it stands.</summary>
    public required CutoutState State { get; init; }

    /// <summary>How many drawings and cutouts come before it; 0 unless it waits.</summary>
    public int Ahead { get; init; }

    /// <summary>The name of the model that finds the silhouettes.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights it was cut with; null until it is cut.</summary>
    public string? Revision { get; init; }

    /// <summary>The program that ran the model and its version; null until it is cut.</summary>
    public string? Engine { get; init; }

    /// <summary>Whether somebody waits for it.</summary>
    public required Urgency Urgency { get; init; }

    /// <summary>Width of the picture in pixels, the right way up; every silhouette has the same.</summary>
    public required int Width { get; init; }

    /// <summary>Height of the picture in pixels, the right way up; every silhouette has the same.</summary>
    public required int Height { get; init; }

    /// <summary>When the server accepted it.</summary>
    public required DateTimeOffset AskedAt { get; init; }

    /// <summary>When cutting began the last time; null while it waits.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>When it finished; null until then.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>When the server forgets it and deletes its files; null until it finishes.</summary>
    public DateTimeOffset? KeptUntil { get; init; }

    /// <summary>Why it was not cut; null unless it failed.</summary>
    public ImageryRefusal? Failure { get; init; }

    /// <summary>What was found; empty until it is cut, and afterwards when the picture shows nothing to cut out.</summary>
    public IReadOnlyList<Silhouette> Silhouettes { get; set; } = [];
}
