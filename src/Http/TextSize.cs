using System.Runtime.CompilerServices;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>Whether the words of a request are few enough to be sent.</summary>
internal static class TextSize
{
    /// <summary>The most characters of one request, in all its words together.</summary>
    /// <remarks>
    /// Not what the server accepts, which it says itself and in better words, but what it still answers at all: it closes the
    /// connection on megabytes, which reads as an outage, and 5 MB of words were sent five times in eight seconds.
    /// </remarks>
    private const int MaxCharacters = 100_000;

    /// <summary>Refuses words of more than 100 000 characters.</summary>
    public static void ThrowIfTooLong(string text, [CallerArgumentExpression(nameof(text))] string? name = null) =>
        ArgumentOutOfRangeException.ThrowIfGreaterThan(text.Length, MaxCharacters, name);

    /// <summary>The same for several texts, counted together.</summary>
    public static void ThrowIfTooLong(IReadOnlyList<string> texts, [CallerArgumentExpression(nameof(texts))] string? name = null) =>
        ArgumentOutOfRangeException.ThrowIfGreaterThan(texts.Sum(text => (long)text.Length), MaxCharacters, name);
}
