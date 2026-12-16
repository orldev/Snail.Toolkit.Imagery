namespace Snail.Toolkit.Imagery;

/// <summary>What the server holds to whatever it is asked for, for a caller that checks before it asks.</summary>
public static class ImageryLimits
{
    /// <summary>The largest file of a picture that is sent, in bytes.</summary>
    public const int MostPictureBytes = 50_000_000;

    /// <summary>The most pixels of a picture that is sent.</summary>
    public const int MostPicturePixels = 50_000_000;

    /// <summary>The shortest side of a picture that is sent, in pixels.</summary>
    public const int LeastPictureSide = 16;

    /// <summary>The longest the server holds a question open while what it asks after is unfinished.</summary>
    public static TimeSpan MostWait { get; } = TimeSpan.FromSeconds(50);
}
