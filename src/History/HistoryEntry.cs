using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;

namespace Snail.Toolkit.Imagery.History;

/// <summary>How finished work was done, enough to do it again over the same pictures.</summary>
/// <remarks>
/// One shape for every kind of work, so that a program keeps all of it in one table; what a kind does not have is null or empty. A property
/// with a default is set and not init, for the reason <see cref="DrawingRequest"/> gives.
/// </remarks>
public sealed record HistoryEntry
{
    /// <summary>The id of the work, which a drawn picture carries in its <see cref="PictureMark"/>.</summary>
    public required Guid Id { get; init; }

    /// <summary>What was done.</summary>
    public WorkKind Kind { get; set; } = WorkKind.Drawing;

    /// <summary>The name of the model that did it.</summary>
    public required string Model { get; init; }

    /// <summary>The revision of the model's weights; null when the server named none.</summary>
    public string? Revision { get; init; }

    /// <summary>The program that did it and its version; null when the server named none.</summary>
    public string? Engine { get; init; }

    /// <summary>When it was finished.</summary>
    public required DateTimeOffset EndedAt { get; init; }

    /// <summary>The words it was drawn from; null when it was not drawn.</summary>
    public string? Prompt { get; init; }

    /// <summary>Steps of the model; null when it was not drawn.</summary>
    public int? Steps { get; init; }

    /// <summary>How many photos an editing began with; 0 for any other kind.</summary>
    public int Photos { get; init; }

    /// <summary>The drawn pictures, with the seed and the size of each; empty when nothing was drawn.</summary>
    public IReadOnlyList<DrawnPicture> Pictures { get; set; } = [];

    /// <summary>The boxes a cutout was asked for with; empty when the subject of the picture was cut out, and for any other kind.</summary>
    public IReadOnlyList<PictureBox> Boxes { get; set; } = [];

    /// <summary>What was cut out; empty when nothing was.</summary>
    public IReadOnlyList<Silhouette> Silhouettes { get; set; } = [];

    /// <summary>How many times larger an enlargement made its picture; null for any other kind.</summary>
    public int? Scale { get; init; }

    /// <summary>Width in pixels of what was cut out or enlarged; null for drawn pictures, each of which has its own.</summary>
    public int? Width { get; init; }

    /// <summary>Height in pixels of what was cut out or enlarged; null for drawn pictures, each of which has its own.</summary>
    public int? Height { get; init; }

    /// <summary>The entry of a finished drawing, for a program that follows its drawings itself with <see cref="IDrawings.FindAsync"/>.</summary>
    /// <param name="request">What was asked for.</param>
    /// <param name="report">How it ended.</param>
    /// <param name="photos">How many photos went with the request.</param>
    public static HistoryEntry Of(DrawingRequest request, DrawingReport report, int photos = 0)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(report);
        ArgumentOutOfRangeException.ThrowIfNegative(photos);

        return new HistoryEntry
        {
            Id = report.Id,
            Kind = photos > 0 ? WorkKind.Editing : WorkKind.Drawing,
            Model = report.Model,
            Revision = report.Revision,
            Engine = report.Engine,
            EndedAt = report.EndedAt ?? report.AskedAt,
            Prompt = request.Prompt,
            Steps = report.Steps,
            Photos = photos,
            Pictures = report.Pictures
        };
    }

    /// <summary>The entry of a finished cutout, for a program that follows its cutouts itself with <see cref="ICutouts.FindAsync"/>.</summary>
    /// <param name="request">What was asked for.</param>
    /// <param name="report">How it ended.</param>
    public static HistoryEntry Of(CutoutRequest request, CutoutReport report)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(report);

        return new HistoryEntry
        {
            Id = report.Id,
            Kind = WorkKind.Cutout,
            Model = report.Model,
            Revision = report.Revision,
            Engine = report.Engine,
            EndedAt = report.EndedAt ?? report.AskedAt,
            Boxes = request.Boxes,
            Silhouettes = report.Silhouettes,
            Width = report.Width,
            Height = report.Height
        };
    }

    /// <summary>The entry of a finished enlargement, for a program that follows its enlargements itself with <see cref="IEnlargements.FindAsync"/>.</summary>
    /// <param name="request">What was asked for.</param>
    /// <param name="report">How it ended.</param>
    public static HistoryEntry Of(EnlargementRequest request, EnlargementReport report)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(report);

        return new HistoryEntry
        {
            Id = report.Id,
            Kind = WorkKind.Enlargement,
            Model = report.Model,
            Revision = report.Revision,
            Engine = report.Engine,
            EndedAt = report.EndedAt ?? report.AskedAt,
            Scale = request.Scale,
            Width = report.Width,
            Height = report.Height
        };
    }
}
