using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary>The picture server: asks for drawings, cutouts and enlargements, follows them and reads what came of them, and manages the models.</summary>
/// <remarks>
/// A refusal is an <see cref="ImageryException"/>. The client picks the id of a piece of work, so asking again after a
/// lost answer finds the first one instead of starting a second.
/// </remarks>
public interface IImageryClient
{
    /// <summary>Draws from words and waits for the end, whether it ends with pictures or with <see cref="DrawingReport.Failure"/>.</summary>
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

    /// <summary>Draws from photos and words about them, and waits for the end, whether it ends with pictures or with <see cref="DrawingReport.Failure"/>.</summary>
    /// <remarks>
    /// What comes of it is a drawing like any other: <see cref="FindDrawingAsync"/>, <see cref="ReadPictureAsync"/> and
    /// <see cref="TryRemoveDrawingAsync"/> take its id. Outages and cancelling are met as in <see cref="DrawAsync"/>.
    /// </remarks>
    /// <param name="photos">The bytes of 1 to <see cref="DrawingLimits.MostPhotos"/> PNG, JPEG or WebP files within <see cref="ImageryLimits"/>; the words may call them the first, the second and so on.</param>
    /// <param name="request">What to make of them; its <see cref="DrawingRequest.Model"/> is one for <see cref="ModelPurpose.Editing"/>.</param>
    /// <param name="progress">Told each time the drawing is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the drawing.</param>
    Task<DrawingReport> EditAsync(IReadOnlyList<ReadOnlyMemory<byte>> photos, DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for a drawing from photos and answers at once; the same id with the same request and photos answers with the drawing already there.</summary>
    Task<DrawingReport> StartEditingAsync(Guid id, IReadOnlyList<ReadOnlyMemory<byte>> photos, DrawingRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where a drawing stands; null when the server does not know it.</summary>
    /// <param name="id">The drawing.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished drawing to change, at most <see cref="ImageryLimits.MostWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the drawing.</param>
    Task<DrawingReport?> FindDrawingAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of a picture; null when there is no such drawing or picture.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>.</remarks>
    /// <param name="id">The drawing.</param>
    /// <param name="number">The picture's number within it, from 1.</param>
    /// <param name="form">The PNG as drawn, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default);

    /// <summary>Removes a drawing: stops it when it is unfinished and deletes its pictures; false when the server does not know it.</summary>
    Task<bool> TryRemoveDrawingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Cuts the subject out of a picture, or the things inside boxes, and waits for the end, whether it ends with silhouettes or with <see cref="CutoutReport.Failure"/>.</summary>
    /// <remarks>
    /// Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>. When
    /// <paramref name="cancellationToken"/> is cancelled, the cutout is removed from the server as well.
    /// </remarks>
    /// <param name="picture">The bytes of a PNG, JPEG or WebP file within <see cref="ImageryLimits"/>.</param>
    /// <param name="request">What to cut out; the subject of the picture when null.</param>
    /// <param name="progress">Told each time the cutout is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the cutting.</param>
    Task<CutoutReport> CutOutAsync(ReadOnlyMemory<byte> picture, CutoutRequest? request = null, IProgress<CutoutReport>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for a cutout and answers at once; the same id with the same request and picture answers with the cutout already there.</summary>
    Task<CutoutReport> StartCutoutAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where a cutout stands; null when the server does not know it.</summary>
    /// <param name="id">The cutout.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished cutout to change, at most <see cref="ImageryLimits.MostWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the cutting.</param>
    Task<CutoutReport?> FindCutoutAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of a silhouette; null when there is no such cutout or silhouette.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>.</remarks>
    /// <param name="id">The cutout.</param>
    /// <param name="number">The silhouette's number within it, from 1.</param>
    /// <param name="form">The thing on transparency, its mask, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadSilhouetteAsync(Guid id, int number, SilhouetteForm form = SilhouetteForm.Cutout, CancellationToken cancellationToken = default);

    /// <summary>Removes a cutout: stops it when it is unfinished and deletes its files; false when the server does not know it.</summary>
    Task<bool> TryRemoveCutoutAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Makes a picture larger, its details drawn anew by a model, and waits for the end, whether it ends enlarged or with <see cref="EnlargementReport.Failure"/>.</summary>
    /// <remarks>
    /// What is transparent comes back on white. Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>.
    /// When <paramref name="cancellationToken"/> is cancelled, the enlargement is removed from the server as well.
    /// </remarks>
    /// <param name="picture">The bytes of a PNG, JPEG or WebP file within <see cref="ImageryLimits"/>, small enough for the result to be within <see cref="EnlargementLimits.MostPixels"/>.</param>
    /// <param name="request">How to enlarge it; twice when null.</param>
    /// <param name="progress">Told each time the enlargement is heard of, unfinished or not; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting and the enlarging.</param>
    Task<EnlargementReport> EnlargeAsync(ReadOnlyMemory<byte> picture, EnlargementRequest? request = null, IProgress<EnlargementReport>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for an enlargement and answers at once; the same id with the same request and picture answers with the enlargement already there.</summary>
    Task<EnlargementReport> StartEnlargementAsync(Guid id, ReadOnlyMemory<byte> picture, EnlargementRequest request, CancellationToken cancellationToken = default);

    /// <summary>Where an enlargement stands; null when the server does not know it.</summary>
    /// <param name="id">The enlargement.</param>
    /// <param name="wait">How long the server may hold the answer for the state of an unfinished enlargement to change, at most <see cref="ImageryLimits.MostWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the enlarging.</param>
    Task<EnlargementReport?> FindEnlargementAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>The bytes of the larger picture; null when there is no such enlargement or it is not finished.</summary>
    /// <remarks>Waits out a server that stops answering for up to <see cref="ImageryOptions.Patience"/>.</remarks>
    /// <param name="id">The enlargement.</param>
    /// <param name="form">The PNG as made, or a small JPEG.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    Task<byte[]?> ReadEnlargementAsync(Guid id, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default);

    /// <summary>Removes an enlargement: stops it when it is unfinished and deletes its files; false when the server does not know it.</summary>
    Task<bool> TryRemoveEnlargementAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The models the server can run, installed or not.</summary>
    Task<IReadOnlyList<ImageryModel>> GetModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>A model by its name; null when the server does not know it.</summary>
    /// <param name="name">The name.</param>
    /// <param name="wait">How long the server may hold the answer for an installation to end, at most <see cref="ImageryLimits.MostWait"/>; at once when zero.</param>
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
    /// <remarks>The key has to allow managing models. A model with work in the line stays in any case.</remarks>
    /// <param name="name">The model.</param>
    /// <param name="evenIfUsed">Removes it although others use it; otherwise that is a refusal of type <see cref="RefusalTypes.InUse"/> that names them.</param>
    /// <param name="cancellationToken">Stops the asking.</param>
    Task<bool> TryRemoveModelAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default);

    /// <summary>The state of the server.</summary>
    Task<ImageryStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
