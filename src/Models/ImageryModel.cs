using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Models;

/// <summary>A model the server can run.</summary>
public sealed record ImageryModel
{
    /// <summary>The name a request gives it.</summary>
    public required string Name { get; init; }

    /// <summary>The name people know it by.</summary>
    public required string Title { get; init; }

    /// <summary>What it is for.</summary>
    public required ModelPurpose Purpose { get; init; }

    /// <summary>The license of its weights, as an SPDX identifier.</summary>
    public required string License { get; init; }

    /// <summary>Whether its weights are on the server.</summary>
    public required bool IsInstalled { get; init; }

    /// <summary>Whether it runs when a request for its purpose names no model.</summary>
    public required bool IsDefault { get; init; }

    /// <summary>Steps it takes when a request names none; null for a model that does not draw.</summary>
    [JsonPropertyName("usualSteps")]
    public int? DefaultSteps { get; init; }

    /// <summary>What its weights take on the server's disk, or would take once installed.</summary>
    public required long Bytes { get; init; }

    /// <summary>The revision of the weights the server runs.</summary>
    public required string Revision { get; init; }

    /// <summary>The installation under way, or the last one when it failed; null otherwise.</summary>
    public ModelInstallation? Installation { get; init; }

    /// <summary>When it last ran through this server; null when it never did.</summary>
    /// <remarks>Programs that run the same weights past the server are not counted: <see cref="SharedWith"/> names them.</remarks>
    public DateTimeOffset? LastUsedAt { get; init; }

    /// <summary>Since when nobody needs its weights, and deleting them would cost nothing; null when somebody may.</summary>
    /// <remarks>Set once a month has passed without use, and never for a default model or one that is in <see cref="SharedWith"/>.</remarks>
    public DateTimeOffset? UnusedSince { get; init; }

    /// <summary>Whether it was put on the list by <see cref="IModels.AddAsync"/>; such a model leaves the list with its weights.</summary>
    public bool IsAdded { get; init; }

    /// <summary>The clients it ever ran for, by name.</summary>
    public IReadOnlyList<string> UsedBy { get; set; } = [];

    /// <summary>The programs that run the same weights past the server, as its operator named them.</summary>
    public IReadOnlyList<string> SharedWith { get; set; } = [];
}
