namespace Snail.Toolkit.Imagery.Models;

/// <summary>The models of the server: which there are, and bringing them in and out.</summary>
/// <remarks>A refusal is an <see cref="ImageryException"/>.</remarks>
public interface IModels
{
    /// <summary>The models the server can run, installed or not.</summary>
    Task<IReadOnlyList<ImageryModel>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>A model by its name; null when the server does not know it.</summary>
    /// <param name="name">The name.</param>
    /// <param name="wait">How long the server may hold the answer for an installation to end, at most <see cref="ImageryLimits.MaxWait"/>; at once when zero.</param>
    /// <param name="cancellationToken">Stops the asking, not the installation.</param>
    Task<ImageryModel?> FindAsync(string name, TimeSpan wait = default, CancellationToken cancellationToken = default);

    /// <summary>Downloads the weights of a model and waits for the end, whether it ends installed or with <see cref="ModelInstallation.Failure"/>.</summary>
    /// <remarks>
    /// Gigabytes that take minutes. Waits out a server that stops answering for up to <see cref="ImageryOptions.RetryTimeout"/>.
    /// Cancelling ends the waiting alone, since others may wait for the same model: <see cref="TryRemoveAsync"/> stops the download.
    /// </remarks>
    /// <param name="name">The model.</param>
    /// <param name="progress">Told each time the installation is heard of; nobody when null.</param>
    /// <param name="cancellationToken">Stops the waiting.</param>
    Task<ImageryModel> InstallAsync(string name, IProgress<ImageryModel>? progress = null, CancellationToken cancellationToken = default);

    /// <summary>Asks for the weights of a model and answers at once; one already installed or on its way stays as it is.</summary>
    /// <remarks>The key has to allow managing models.</remarks>
    Task<ImageryModel> StartInstallingAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Deletes the weights of a model, or stops their download; false when the server has neither.</summary>
    /// <remarks>The key has to allow managing models. A model with work in the line stays in any case.</remarks>
    /// <param name="name">The model.</param>
    /// <param name="evenIfUsed">Removes it although others use it; otherwise that is a refusal of type <see cref="RefusalTypes.InUse"/> that names them.</param>
    /// <param name="cancellationToken">Stops the asking.</param>
    Task<bool> TryRemoveAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default);
}
