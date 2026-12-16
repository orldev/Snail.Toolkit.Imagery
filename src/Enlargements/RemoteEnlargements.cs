namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary><see cref="IEnlargements"/> at /enlargements of the server.</summary>
internal sealed class RemoteEnlargements(ServerCalls server) : IEnlargements
{
    /// <inheritdoc/>
    public async Task<EnlargementReport> EnlargeAsync(
        ReadOnlyMemory<byte> picture,
        EnlargementRequest? request = null,
        IProgress<EnlargementReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Guid id = Guid.CreateVersion7();

        return await server.FollowAsync(
            token => StartAsync(id, picture, request ?? new EnlargementRequest(), token),
            report => report.State is EnlargementState.Waiting or EnlargementState.Enlarging,
            token => FindAsync(id, ImageryLimits.MostWait, token),
            AddressOf(id),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<EnlargementReport> StartAsync(Guid id, ReadOnlyMemory<byte> picture, EnlargementRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = RequestForm.Of(request, ImageryJson.Default.EnlargementRequest, "picture", picture);

        return await server.PutAsync(AddressOf(id), body, ImageryJson.Default.EnlargementReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<EnlargementReport?> FindAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default) =>
        server.FindAsync(AddressOf(id), wait, ImageryJson.Default.EnlargementReport, cancellationToken);

    /// <inheritdoc/>
    public Task<byte[]?> ReadPictureAsync(Guid id, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default)
    {
        string address = $"{AddressOf(id)}/picture";

        return server.FindBytesAsync(form == PictureForm.Preview ? $"{address}/preview" : address, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveAsync(Guid id, CancellationToken cancellationToken = default) => server.TryRemoveAsync(AddressOf(id), cancellationToken);

    private static string AddressOf(Guid id) => $"enlargements/{id:D}";
}
