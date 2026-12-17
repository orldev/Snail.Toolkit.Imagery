using System.Runtime.CompilerServices;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>Whether a picture is small enough to be sent.</summary>
internal static class PictureSize
{
    /// <summary>Refuses a picture of more than <see cref="ImageryLimits.MaxPictureBytes"/>.</summary>
    /// <remarks>
    /// Checked here and not left to the server: it closes the connection on a body that is too large, which reads as an outage,
    /// and the picture was sent again and again until the retry timeout was over, 60 MB five times in eight seconds.
    /// </remarks>
    public static void ThrowIfTooLarge(ReadOnlyMemory<byte> picture, [CallerArgumentExpression(nameof(picture))] string? name = null) =>
        ArgumentOutOfRangeException.ThrowIfGreaterThan(picture.Length, ImageryLimits.MaxPictureBytes, name);
}
