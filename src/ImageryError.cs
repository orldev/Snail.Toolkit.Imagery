using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery;

/// <summary>Why the server did not do what was asked: the body of every error it answers.</summary>
/// <remarks>The server writes <paramref name="Message"/> as "error".</remarks>
/// <param name="Message">What went wrong.</param>
/// <param name="Hint">What to do about it; null when there is nothing to do.</param>
/// <param name="Type">The kind of failure, a word to branch on; one of <see cref="ErrorTypes"/>.</param>
public sealed record ImageryError([property: JsonPropertyName("error")] string Message, string? Hint, string Type);
