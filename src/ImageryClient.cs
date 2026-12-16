using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary><see cref="IImageryClient"/> over one <see cref="HttpClient"/> configured by AddImagery.</summary>
public sealed class ImageryClient : IImageryClient
{
    private readonly ServerCalls _server;

    /// <summary>A client over <paramref name="http"/>, whose address, key and timeout are already set.</summary>
    /// <param name="http">What carries the calls.</param>
    /// <param name="options">How long a silent server is waited out.</param>
    /// <param name="time">Measures the silence; the clock of the system when null.</param>
    /// <param name="logger">Told when the server falls silent and when it is back; nobody when null.</param>
    public ImageryClient(HttpClient http, IOptions<ImageryOptions> options, TimeProvider? time = null, ILogger<ImageryClient>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);

        Patience patience = new(options.Value.Patience, time ?? TimeProvider.System, logger ?? NullLogger<ImageryClient>.Instance);

        _server = new ServerCalls(http, patience);
        Drawings = new RemoteDrawings(_server);
        Cutouts = new RemoteCutouts(_server);
        Enlargements = new RemoteEnlargements(_server);
        Embeddings = new RemoteEmbeddings(_server);
        Models = new RemoteModels(_server);
    }

    /// <inheritdoc/>
    public IDrawings Drawings { get; }

    /// <inheritdoc/>
    public ICutouts Cutouts { get; }

    /// <inheritdoc/>
    public IEnlargements Enlargements { get; }

    /// <inheritdoc/>
    public IEmbeddings Embeddings { get; }

    /// <inheritdoc/>
    public IModels Models { get; }

    /// <inheritdoc/>
    public Task<ImageryStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        _server.GetAsync("status", ImageryJson.Default.ImageryStatus, cancellationToken);
}
