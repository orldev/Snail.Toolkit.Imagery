namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>An enlargement as the server knows it.</summary>
public sealed record EnlargementReport
{
    /// <summary>The id the client gave it.</summary>
    public required Guid Id { get; init; }

    /// <summary>Where it stands.</summary>
    public required EnlargementState State { get; init; }

    /// <summary>How many works of every kind come before it; 0 unless it waits.</summary>
    public int Ahead { get; init; }

    /// <summary>The name of the model that enlarges it.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights it was enlarged with; null until it is enlarged.</summary>
    public string? Revision { get; init; }

    /// <summary>The program that enlarged it and its version; null until it is enlarged.</summary>
    public string? Engine { get; init; }

    /// <summary>Whether somebody waits for it.</summary>
    public required Urgency Urgency { get; init; }

    /// <summary>Width of the larger picture in pixels, the right way up.</summary>
    /// <remarks>An even number: a side that would be odd is a pixel shorter.</remarks>
    public required int Width { get; init; }

    /// <summary>Height of the larger picture in pixels, an even number as <see cref="Width"/> is.</summary>
    public required int Height { get; init; }

    /// <summary>When the server accepted it.</summary>
    public required DateTimeOffset AskedAt { get; init; }

    /// <summary>When enlarging began the last time; null while it waits.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>When it finished; null until then.</summary>
    public DateTimeOffset? EndedAt { get; init; }

    /// <summary>When the server forgets it and deletes its files; null until it finishes.</summary>
    public DateTimeOffset? KeptUntil { get; init; }

    /// <summary>Why there is no larger picture; null unless it failed.</summary>
    public ImageryRefusal? Failure { get; init; }
}
