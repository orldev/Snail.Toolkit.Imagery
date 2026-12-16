namespace Snail.Toolkit.Imagery;

/// <summary>The state of the server, as a client with a key sees it.</summary>
public sealed record ImageryStatus
{
    /// <summary>The server's version.</summary>
    public required string Version { get; init; }

    /// <summary>The name the server knows this client by.</summary>
    public required string Client { get; init; }

    /// <summary>The program that draws and its version; null when it is not installed.</summary>
    public string? Engine { get; init; }

    /// <summary>Whether something is being drawn or cut out now, for any client.</summary>
    public required bool IsBusy { get; init; }

    /// <summary>How many drawings and cutouts of all clients wait.</summary>
    public required int Waiting { get; init; }

    /// <summary>Free space on the disk that holds the pictures.</summary>
    public required long FreeBytes { get; init; }
}
