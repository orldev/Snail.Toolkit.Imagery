namespace Snail.Toolkit.Imagery;

/// <summary>The words of <see cref="ImageryRefusal.Type"/>.</summary>
public static class RefusalTypes
{
    /// <summary>The request cannot be drawn as it is written.</summary>
    public const string Arguments = "arguments";

    /// <summary>The key is missing or unknown.</summary>
    public const string Unauthorized = "unauthorized";

    /// <summary>There is no such drawing, picture or model, or it belongs to another client.</summary>
    public const string NotFound = "notFound";

    /// <summary>The id already names a different drawing.</summary>
    public const string Conflict = "conflict";

    /// <summary>The model's weights are not on the server.</summary>
    public const string NotInstalled = "notInstalled";

    /// <summary>The client has as many unfinished drawings as it may.</summary>
    public const string TooMany = "tooMany";

    /// <summary>The program that draws ended with an error.</summary>
    public const string Engine = "engine";

    /// <summary>The drawing took longer than the server allows.</summary>
    public const string Timeout = "timeout";

    /// <summary>The server was stopped in the middle of the drawing too many times.</summary>
    public const string Interrupted = "interrupted";

    /// <summary>The server failed in a way it did not foresee; also what a body without a refusal reads as.</summary>
    public const string Internal = "internal";
}
