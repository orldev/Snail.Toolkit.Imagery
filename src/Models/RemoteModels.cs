namespace Snail.Toolkit.Imagery.Models;

/// <summary><see cref="IModels"/> at /models of the server.</summary>
internal sealed class RemoteModels(ServerCalls server) : IModels
{
    /// <remarks>Short of the most the server holds an answer: between two answers nobody hears how far a download is.</remarks>
    private static readonly TimeSpan PauseOfProgress = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    public Task<IReadOnlyList<ImageryModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        server.GetAsync("models", ImageryJson.Default.IReadOnlyListImageryModel, cancellationToken);

    /// <inheritdoc/>
    public async Task<ImageryModel?> FindAsync(string name, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return await server.FindAsync(AddressOf(name), wait, ImageryJson.Default.ImageryModel, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<ImageryModel> InstallAsync(string name, IProgress<ImageryModel>? progress = null, CancellationToken cancellationToken = default)
    {
        ImageryModel model = await server.PatientlyAsync(() => StartInstallingAsync(name, cancellationToken), cancellationToken).ConfigureAwait(false);
        progress?.Report(model);

        while (model.Installation is { Failure: null })
        {
            model = await server.PatientlyAsync(() => FindAsync(name, PauseOfProgress, cancellationToken), cancellationToken).ConfigureAwait(false)
                ?? throw Refusals.Gone($"The server no longer knows the model '{name}'.");
            progress?.Report(model);
        }

        return model.IsInstalled || model.Installation is not null ? model : throw Refusals.Gone($"The installation of '{name}' was stopped before it was finished.");
    }

    /// <inheritdoc/>
    public Task<ImageryModel> StartInstallingAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return server.PutAsync(AddressOf(name), ImageryJson.Default.ImageryModel, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return server.TryRemoveAsync(AddressOf(name), "evenIfUsed", evenIfUsed ? "true" : null, cancellationToken);
    }

    private static string AddressOf(string name) => $"models/{Uri.EscapeDataString(name)}";
}
