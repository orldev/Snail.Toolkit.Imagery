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
    /// <remarks>Has to leave room above <see cref="ImageryLimits.MostWait"/>, the longest the server holds a question open.</remarks>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);

    /// <summary>How long drawing, cutting out, enlarging, embedding, installing and reading a file keep asking a server that stopped answering, from its first silence, before they give up.</summary>
    /// <remarks>
    /// The work survives a restart of the server and a lost connection, so waiting one out loses nothing. It covers the first
    /// call too: a server that is off is reported only once the patience is over. Zero gives up at the first silence, as every
    /// other call does.
    /// </remarks>
    public TimeSpan Patience { get; set; } = TimeSpan.FromMinutes(1);
}
