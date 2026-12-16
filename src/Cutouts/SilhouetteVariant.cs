namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>Which variant of a silhouette is read.</summary>
public enum SilhouetteVariant
{
    /// <summary>A PNG of the picture with everything but the thing transparent, the colour of the background taken out of its edges.</summary>
    Cutout = 0,

    /// <summary>A grey PNG as large as the picture: white where the thing is, black elsewhere.</summary>
    Mask = 1,

    /// <summary>A small JPEG to look at, the cutout on a checkerboard.</summary>
    Preview = 2
}
