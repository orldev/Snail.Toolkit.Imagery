namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>A drawing as the server knows it.</summary>
/// <remarks>A property with a default is set and not init, for the reason <see cref="DrawingRequest"/> gives.</remarks>
public sealed record DrawingReport : WorkReport
{
    /// <summary>Where it stands.</summary>
    public required DrawingState State { get; init; }

    /// <summary>Steps of the model.</summary>
    public required int Steps { get; init; }

    /// <summary>The pictures; empty until it is drawn.</summary>
    public IReadOnlyList<DrawnPicture> Pictures { get; set; } = [];

    internal override bool IsFinished => State is not (DrawingState.Waiting or DrawingState.Drawing);

    internal override bool HasPictures => State == DrawingState.Drawn;
}
