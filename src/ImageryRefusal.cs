namespace Snail.Toolkit.Imagery;

/// <summary>Why the server did not do what was asked: the body of every error it answers.</summary>
/// <param name="Error">What went wrong.</param>
/// <param name="Hint">What to do about it; null when there is nothing to do.</param>
/// <param name="Type">The kind of failure, a word to branch on; one of <see cref="RefusalTypes"/>.</param>
public sealed record ImageryRefusal(string Error, string? Hint, string Type);
