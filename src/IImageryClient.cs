using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary>The picture server: asks for a drawing, follows it and reads its pictures, and manages the models that draw.</summary>
/// <remarks>
/// A refusal is an <see cref="ImageryException"/>. The client picks the id of a drawing, so asking again after a lost
/// answer finds the first drawing instead of starting a second.
/// </remarks>
public interface IImageryClient
{
    /// <summary>Draws and waits for the end, whether it ends with pictures or with <see cref="DrawingReport.Failure"/>.</summary>
    /// <remarks>
    /// Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>. When
    /// <paramref name="cancellationToken"/> is cancelled, the drawing is removed from the server as well.
    /// </remarks>
    /// <param name="request">What to draw.</param>
    /// <param name="progress">Told each time the drawing is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the drawing.</param>
    Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for a drawing and answers at once; the same id with the same request answers with the drawing already there.</summary>
    Task<DrawingReport> StartDrawingAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where a drawing stands; null when the server does not know it.</summary>
    /// <param name="id">The drawing.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished drawing to change, at most <see cref="DrawingLimits.MostWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the drawing.</param>
    Task<DrawingReport?> FindDrawingAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of a picture; null when there is no such drawing or picture.</summary>
    /// <param name="id">The drawing.</param>
    /// <param name="number">The picture's number within it, from 1.</param>
    /// <param name="form">The PNG as drawn, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default);

    /// <summary>Removes a drawing: stops it when it is unfinished and deletes its pictures; false when the server does not know it.</summary>
    Task<bool> TryRemoveDrawingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The models the server can draw with, installed or not.</summary>
    Task<IReadOnlyList<ImageryModel>> GetModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>A model by its name; null when the server does not know it.</summary>
    /// <param name="name">The name.</param>
    /// <param name="wait">How long the server may hold the answer for an installation to end, at most <see cref="DrawingLimits.MostWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the installation.</param>
    Task<ImageryModel?> FindModelAsync(string name, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>Downloads the weights of a model and waits for the end, whether it ends installed or with <see cref="ModelInstallation.Failure"/>.</summary>
    /// <remarks>
    /// Gigabytes that take minutes. Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>.
    /// Cancelling ends the waiting alone, since others may wait for the same model: <see cref="TryRemoveModelAsync"/> stops the download.
    /// </remarks>
    /// <param name="name">The model.</param>
    /// <param name="progress">Told each time the installation is heard of; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting.</param>
    Task<ImageryModel> InstallModelAsync(string name, IProgress<ImageryModel>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for the weights of a model and answers at once; one already installed or on its way stays as it is.</summary>
    /// <remarks>The key has to allow managing models.</remarks>
    Task<ImageryModel> StartInstallingModelAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Deletes the weights of a model, or stops their download; false when the server has neither.</summary>
    /// <remarks>The key has to allow managing models. A model with drawings in the line stays in any case.</remarks>
    /// <param name="name">The model.</param>
    /// <param name="evenIfUsed">Removes it although others use it; otherwise that is a refusal of type <see cref="RefusalTypes.InUse"/> that names them.</param>
    /// <param name="cancellationToken">Stops the asking.</param>
    Task<bool> TryRemoveModelAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default);

    /// <summary>The state of the server.</summary>
    Task<ImageryStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
