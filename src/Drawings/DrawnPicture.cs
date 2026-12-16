namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>One picture of a finished drawing.</summary>
/// <param name="Number">Its number within the drawing, from 1, in the order of the seeds.</param>
/// <param name="Seed">The seed it was drawn from.</param>
/// <param name="Width">Width in pixels.</param>
/// <param name="Height">Height in pixels.</param>
/// <param name="Bytes">Size of the PNG file.</param>
public sealed record DrawnPicture(int Number, int Seed, int Width, int Height, long Bytes);
