namespace Snail.Toolkit.Imagery;

/// <summary>The words of <see cref="ImageryRefusal.Type"/>.</summary>
public static class RefusalTypes
{
    /// <summary>The request cannot be met as it is written, or its picture cannot be read.</summary>
    public const string Arguments = "arguments";

    /// <summary>The key is missing or unknown.</summary>
    public const string Unauthorized = "unauthorized";

    /// <summary>There is no such work, picture or model, or it belongs to another client.</summary>
    public const string NotFound = "notFound";

    /// <summary>The key is known and does not allow this.</summary>
    public const string Forbidden = "forbidden";

    /// <summary>The id already names different work, or the model is being removed at this moment.</summary>
    public const string Conflict = "conflict";

    /// <summary>The model's weights are not on the server.</summary>
    public const string NotInstalled = "notInstalled";

    /// <summary>Somebody still uses the model, so it is not removed.</summary>
    public const string InUse = "inUse";

    /// <summary>The server's disk has no room for the model.</summary>
    public const string NoSpace = "noSpace";

    /// <summary>The license of the model forbids products, or the server cannot tell what it allows.</summary>
    public const string License = "license";

    /// <summary>The client has as much unfinished work as it may.</summary>
    public const string TooMany = "tooMany";

    /// <summary>The server is busy with other work and kept nothing of this call.</summary>
    /// <remarks><see cref="Embeddings.IEmbeddings.EmbedAsync"/> asks again by itself, so its caller does not meet it.</remarks>
    public const string Busy = "busy";

    /// <summary>The program that draws, cuts out, enlarges, embeds, downloads or removes ended with an error.</summary>
    public const string Engine = "engine";

    /// <summary>The work took longer than the server allows.</summary>
    public const string Timeout = "timeout";

    /// <summary>The server was stopped in the middle of the work too many times.</summary>
    public const string Interrupted = "interrupted";

    /// <summary>The server failed in a way it did not foresee; also what a body without a refusal reads as.</summary>
    public const string Internal = "internal";
}
