using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.History;
using Snail.Toolkit.Imagery.Http;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary><see cref="IImageryClient"/> over one <see cref="HttpClient"/> configured by AddImagery.</summary>
public sealed class ImageryClient : IImageryClient
{
    private readonly Transport _transport;

    /// <summary>A client over <paramref name="http"/>, whose address, key and timeout are already set.</summary>
    /// <param name="http">What carries the calls.</param>
    /// <param name="options">How long a silent server is waited out.</param>
    /// <param name="time">Measures the silence; the clock of the system when null.</param>
    /// <param name="logger">Told when the server falls silent and when it is back; nobody when null.</param>
    /// <param name="history">Where finished work is recorded; nowhere when null.</param>
    public ImageryClient(
        HttpClient http,
        IOptions<ImageryOptions> options,
        TimeProvider? time = null,
        ILogger<ImageryClient>? logger = null,
        IHistoryStore? history = null)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);

        logger ??= NullLogger<ImageryClient>.Instance;
        time ??= TimeProvider.System;
        RetryPolicy retryPolicy = new(options.Value.RetryTimeout, time, logger);
        HistoryRecorder recorder = new(history, time, logger);

        _transport = new Transport(http, retryPolicy, time);
        Drawings = new HttpDrawings(_transport, recorder);
        Cutouts = new HttpCutouts(_transport, recorder);
        Enlargements = new HttpEnlargements(_transport, recorder);
        Embeddings = new HttpEmbeddings(_transport);
        Models = new HttpModels(_transport);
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
        _transport.GetAsync("status", ImageryJson.Default.ImageryStatus, cancellationToken);
}
