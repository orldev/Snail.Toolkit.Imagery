using Snail.Toolkit.Imagery.Http;

namespace Snail.Toolkit.Imagery.Models;

/// <summary><see cref="IModels"/> at /models of the server.</summary>
internal sealed class HttpModels(Transport transport) : IModels
{
    private const string Address = "models";

    /// <remarks>Short of the most the server holds an answer: between two answers nobody hears how far a download is.</remarks>
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromSeconds(10);

    /// <inheritdoc/>
    public Task<IReadOnlyList<ImageryModel>> GetAllAsync(CancellationToken cancellationToken = default) =>
        transport.GetAsync(Address, ImageryJson.Default.IReadOnlyListImageryModel, cancellationToken);

    /// <inheritdoc/>
    public async Task<ImageryModel?> FindAsync(string name, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return await transport.FindAsync(AddressOf(name), wait, ImageryJson.Default.ImageryModel, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<ImageryModel> InstallAsync(string name, IProgress<ImageryModel>? progress = null, CancellationToken cancellationToken = default)
    {
        ImageryModel model = await transport.RetryAsync(() => StartInstallingAsync(name, cancellationToken), cancellationToken).ConfigureAwait(false);
        progress?.Report(model);

        while (model.Installation is { Failure: null })
        {
            await transport.PauseAsync(cancellationToken).ConfigureAwait(false);
            model = await transport.RetryAsync(() => FindAsync(name, ProgressInterval, cancellationToken), cancellationToken).ConfigureAwait(false)
                ?? throw ServerErrors.Gone($"The server no longer knows the model '{name}'.");
            progress?.Report(model);
        }

        return model.IsInstalled || model.Installation is not null
            ? model
            : throw ServerErrors.Gone($"The installation of '{name}' was stopped before it was finished.");
    }

    /// <inheritdoc/>
    public Task<ImageryModel> StartInstallingAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return transport.PutAsync(AddressOf(name), ImageryJson.Default.ImageryModel, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ImageryModel> AddAsync(ModelAddition addition, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(addition);

        return transport.PostAsync(Address, addition, ImageryJson.Default.ModelAddition, ImageryJson.Default.ImageryModel, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<UnlistedModel>> GetUnlistedAsync(CancellationToken cancellationToken = default) =>
        transport.GetAsync($"{Address}/unlisted", ImageryJson.Default.IReadOnlyListUnlistedModel, cancellationToken);

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return transport.TryRemoveAsync(AddressOf(name), "evenIfUsed", evenIfUsed ? "true" : null, cancellationToken);
    }

    private static string AddressOf(string name) => $"{Address}/{Uri.EscapeDataString(name)}";
}
