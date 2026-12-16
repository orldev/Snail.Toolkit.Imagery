namespace Snail.Toolkit.Imagery;

/// <summary>Connection settings bound from the "Imagery" configuration section.</summary>
public sealed class ImageryOptions
{
    /// <summary>Name of the configuration section the options are bound from.</summary>
    public const string SectionName = "Imagery";

    /// <summary>Address of the server, such as "http://mini:11540".</summary>
    /// <remarks>Required, and without a default: localhost would hide a deployment that forgot to set it.</remarks>
    public string Address { get; set; } = "";

    /// <summary>The key the server gave this client, sent as a bearer token.</summary>
    public string ApiKey { get; set; } = "";

    /// <summary>Timeout of one HTTP call.</summary>
    /// <remarks>Has to leave room above <see cref="Drawings.DrawingLimits.MostWait"/>, the longest the server holds a question open.</remarks>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

    /// <summary>How long <see cref="IImageryClient.DrawAsync"/> keeps asking a server that stopped answering before it gives up.</summary>
    /// <remarks>A drawing survives a restart of the server and a lost connection, so waiting one out loses nothing.</remarks>
    public TimeSpan Patience { get; set; } = TimeSpan.FromMinutes(1);
}
