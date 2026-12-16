namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>A box in a picture, its edges as shares of the picture's width and height from 0 to 1, the right way up.</summary>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge, past the left one.</param>
/// <param name="Bottom">The bottom edge, below the top one.</param>
public sealed record PictureBox(double Left, double Top, double Right, double Bottom);
