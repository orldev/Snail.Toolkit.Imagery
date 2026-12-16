using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Snail.Toolkit.HttpBuilder.Extensions;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary><see cref="IImageryClient"/> over one <see cref="HttpClient"/> configured by AddImagery.</summary>
/// <remarks>
/// The transport is <see cref="TypedHttpClientBase"/>, shared with the other toolkit clients; its
/// <see cref="HttpBuilderException"/> is translated here and never surfaces.
/// </remarks>
public sealed class ImageryClient(HttpClient http, IOptions<ImageryOptions> options, TimeProvider? time = null, ILogger<ImageryClient>? logger = null)
    : TypedHttpClientBase(http), IImageryClient
{
    /// <remarks>Down to a tick and never with an exponent: the server reads digits with a point and refuses "1E-05".</remarks>
    private const string SecondsFormat = "0.#######";

    private static readonly TimeSpan PauseBetweenTries = TimeSpan.FromSeconds(2);

    /// <remarks>Short of the most the server holds an answer: between two answers nobody hears how far a download is.</remarks>
    private static readonly TimeSpan PauseOfProgress = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan RemovalTimeout = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    private readonly ILogger _logger = logger ?? NullLogger<ImageryClient>.Instance;

    /// <inheritdoc/>
    public async Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid id = Guid.CreateVersion7();

        return await FollowDrawingAsync(id, token => StartDrawingAsync(id, request, token), progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartDrawingAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ReadAsync(Put(AddressOfDrawing(id)).AsJson(request, ImageryJson.Default.DrawingRequest), ImageryJson.Default.DrawingReport, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport> EditAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> photos,
        DrawingRequest request,
        IProgress<DrawingReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);

        Guid id = Guid.CreateVersion7();

        return await FollowDrawingAsync(id, token => StartEditingAsync(id, photos, request, token), progress, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport> StartEditingAsync(Guid id, IReadOnlyList<ReadOnlyMemory<byte>> photos, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ThrowIfNotPhotos(photos);
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = FormOf(request, ImageryJson.Default.DrawingRequest);

        foreach (ReadOnlyMemory<byte> photo in photos)
            AddFile(body, "photo", photo);

        return await ReadAsync(Put(AddressOfDrawing(id)).Content(body), ImageryJson.Default.DrawingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport?> FindDrawingAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ThrowIfTooLong(wait);

        return await FindAsync(AddressOfDrawing(id), wait, ImageryJson.Default.DrawingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOfDrawing(id)}/pictures/{number}");

        return await FindBytesPatientlyAsync(form == PictureForm.Preview ? $"{address}/preview" : address, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveDrawingAsync(Guid id, CancellationToken cancellationToken = default) =>
        TryRemoveAsync(Delete(AddressOfDrawing(id)), cancellationToken);

    /// <inheritdoc/>
    public async Task<CutoutReport> CutOutAsync(
        ReadOnlyMemory<byte> picture,
        CutoutRequest? request = null,
        IProgress<CutoutReport>? progress = null,
        CancellationToken cancellationToken = default)
    {
        Guid id = Guid.CreateVersion7();

        return await FollowAsync(
            token => StartCutoutAsync(id, picture, request ?? new CutoutRequest(), token),
            report => report.State is CutoutState.Waiting or CutoutState.Cutting,
            token => FindCutoutAsync(id, DrawingLimits.MostWait, token),
            AddressOfCutout(id),
            progress,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<CutoutReport> StartCutoutAsync(Guid id, ReadOnlyMemory<byte> picture, CutoutRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        using MultipartFormDataContent body = FormOf(request, ImageryJson.Default.CutoutRequest);
        AddFile(body, "picture", picture);

        return await ReadAsync(Put(AddressOfCutout(id)).Content(body), ImageryJson.Default.CutoutReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<CutoutReport?> FindCutoutAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ThrowIfTooLong(wait);

        return await FindAsync(AddressOfCutout(id), wait, ImageryJson.Default.CutoutReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<byte[]?> ReadSilhouetteAsync(Guid id, int number, SilhouetteForm form = SilhouetteForm.Cutout, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOfCutout(id)}/silhouettes/{number}");
        string ending = form switch
        {
            SilhouetteForm.Mask => "/mask",
            SilhouetteForm.Preview => "/preview",
            _ => ""
        };

        return await FindBytesPatientlyAsync(address + ending, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveCutoutAsync(Guid id, CancellationToken cancellationToken = default) =>
        TryRemoveAsync(Delete(AddressOfCutout(id)), cancellationToken);

    /// <inheritdoc/>
    public Task<IReadOnlyList<ImageryModel>> GetModelsAsync(CancellationToken cancellationToken = default) =>
        ReadAsync(Get("models"), ImageryJson.Default.IReadOnlyListImageryModel, cancellationToken);

    /// <inheritdoc/>
    public async Task<ImageryModel?> FindModelAsync(string name, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ThrowIfTooLong(wait);

        return await FindAsync(AddressOf(name), wait, ImageryJson.Default.ImageryModel, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<ImageryModel> InstallModelAsync(string name, IProgress<ImageryModel>? progress = null, CancellationToken cancellationToken = default)
    {
        ImageryModel model = await AskPatientlyAsync(() => StartInstallingModelAsync(name, cancellationToken), cancellationToken).ConfigureAwait(false);
        progress?.Report(model);

        while (model.Installation is { Failure: null })
        {
            model = await FindPatientlyAsync(name, cancellationToken).ConfigureAwait(false);
            progress?.Report(model);
        }

        return model.IsInstalled || model.Installation is not null ? model : throw Gone($"The installation of '{name}' was stopped before it was finished.");
    }

    /// <inheritdoc/>
    public Task<ImageryModel> StartInstallingModelAsync(string name, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return ReadAsync(Put(AddressOf(name)), ImageryJson.Default.ImageryModel, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveModelAsync(string name, bool evenIfUsed = false, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return TryRemoveAsync(Delete(AddressOf(name)).Query("evenIfUsed", evenIfUsed ? "true" : null), cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ImageryStatus> GetStatusAsync(CancellationToken cancellationToken = default) =>
        ReadAsync(Get("status"), ImageryJson.Default.ImageryStatus, cancellationToken);

    private Task<DrawingReport> FollowDrawingAsync(Guid id, Func<CancellationToken, Task<DrawingReport>> start, IProgress<DrawingReport>? progress, CancellationToken cancellationToken) =>
        FollowAsync(
            start,
            report => report.State is DrawingState.Waiting or DrawingState.Drawing,
            token => FindDrawingAsync(id, DrawingLimits.MostWait, token),
            AddressOfDrawing(id),
            progress,
            cancellationToken);

    /// <summary>Starts a drawing or a cutout and asks after it until it is finished; cancelled, removes it from the server.</summary>
    /// <remarks>One removed meanwhile is a refusal rather than null: somebody else removed what this call waits for.</remarks>
    private async Task<T> FollowAsync<T>(
        Func<CancellationToken, Task<T>> start,
        Func<T, bool> isUnfinished,
        Func<CancellationToken, Task<T?>> find,
        string address,
        IProgress<T>? progress,
        CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            T report = await AskPatientlyAsync(() => start(cancellationToken), cancellationToken).ConfigureAwait(false);
            progress?.Report(report);

            while (isUnfinished(report))
            {
                report = await AskPatientlyAsync(() => find(cancellationToken), cancellationToken).ConfigureAwait(false)
                    ?? throw Gone($"{address} was removed before it was finished.");
                progress?.Report(report);
            }

            return report;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await RemoveQuietlyAsync(address).ConfigureAwait(false);

            throw;
        }
    }

    private async Task<ImageryModel> FindPatientlyAsync(string name, CancellationToken cancellationToken) =>
        await AskPatientlyAsync(() => FindModelAsync(name, PauseOfProgress, cancellationToken), cancellationToken).ConfigureAwait(false)
        ?? throw Gone($"The server no longer knows the model '{name}'.");

    /// <summary>Asks until the server answers, or until it has been silent for the whole patience.</summary>
    /// <remarks>
    /// The silence is counted from the first failure and not from the question: the server may hold a question for 50 seconds
    /// and a call may time out after 100, which is the default patience of 60 spent before the first retry.
    /// </remarks>
    private async Task<T> AskPatientlyAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        long? silentSince = null;

        while (true)
        {
            try
            {
                T answer = await ask().ConfigureAwait(false);

                if (silentSince is { } since)
                    Log.CameBack(_logger, _time.GetElapsedTime(since));

                return answer;
            }
            catch (Exception failure) when (IsOutage(failure, cancellationToken))
            {
                bool isFirst = silentSince is null;
                silentSince ??= _time.GetTimestamp();

                if (_time.GetElapsedTime(silentSince.Value) >= options.Value.Patience)
                    throw;

                if (isFirst)
                    Log.WentSilent(_logger, options.Value.Patience, failure.Message);

                await Task.Delay(PauseBetweenTries, _time, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <remarks>The caller has already given up: a server that does not answer now forgets the work by itself later.</remarks>
    private async Task RemoveQuietlyAsync(string address)
    {
        using CancellationTokenSource limit = new(RemovalTimeout);

        try
        {
            await TryRemoveAsync(Delete(address), limit.Token).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is HttpRequestException or OperationCanceledException or ImageryException)
        {
            return;
        }
    }

    /// <remarks>The work is done and only its file is missing: given up here, the caller would have it drawn or cut a second time.</remarks>
    private Task<byte[]?> FindBytesPatientlyAsync(string address, CancellationToken cancellationToken) =>
        AskPatientlyAsync(() => FindBytesAsync(address, cancellationToken), cancellationToken);

    private async Task<byte[]?> FindBytesAsync(string address, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(Get(address), cancellationToken).ConfigureAwait(false);

            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException refused) when (IsAbsent(refused))
        {
            return null;
        }
    }

    private async Task<T?> FindAsync<T>(string address, TimeSpan wait, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class
    {
        string? seconds = wait == TimeSpan.Zero ? null : wait.TotalSeconds.ToString(SecondsFormat, CultureInfo.InvariantCulture);

        try
        {
            return await ReadAsync(Get(address).Query("wait", seconds), shape, cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException refused) when (IsAbsent(refused))
        {
            return null;
        }
    }

    private static async Task<bool> TryRemoveAsync(IHttpRequestBuilder request, CancellationToken cancellationToken)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(request, cancellationToken).ConfigureAwait(false);

            return true;
        }
        catch (ImageryException refused) when (IsAbsent(refused))
        {
            return false;
        }
    }

    private static async Task<T> ReadAsync<T>(IHttpRequestBuilder request, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return await request.SendAsync(shape, cancellationToken).ConfigureAwait(false) ?? throw new JsonException("The body is empty.");
        }
        catch (HttpBuilderException failure)
        {
            throw Translated(failure);
        }
        catch (Exception failure) when (failure is JsonException or NotSupportedException)
        {
            throw new ImageryException(HttpStatusCode.OK, Unreadable(HttpStatusCode.OK), failure);
        }
    }

    private static async Task<HttpResponseMessage> SendAsync(IHttpRequestBuilder request, CancellationToken cancellationToken)
    {
        try
        {
            return await request.SendCheckedAsync(HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        }
        catch (HttpBuilderException failure)
        {
            throw Translated(failure);
        }
    }

    /// <summary>A form with the request as its first part; it disposes of its parts.</summary>
    private static MultipartFormDataContent FormOf<T>(T request, JsonTypeInfo<T> shape)
    {
        ByteArrayContent words = new(JsonSerializer.SerializeToUtf8Bytes(request, shape));
        words.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        MultipartFormDataContent form = new() { { words, "request" } };

        return form;
    }

    private static void AddFile(MultipartFormDataContent form, string part, ReadOnlyMemory<byte> bytes)
    {
        ReadOnlyMemoryContent file = new(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, part, part);
    }

    private static ImageryException Translated(HttpBuilderException failure)
    {
        HttpStatusCode status = failure.StatusCode ?? HttpStatusCode.InternalServerError;

        return new ImageryException(status, RefusalIn(failure.Body) ?? Unreadable(status), failure);
    }

    private static ImageryRefusal? RefusalIn(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            return JsonSerializer.Deserialize(body, ImageryJson.Default.ImageryRefusal);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ImageryRefusal Unreadable(HttpStatusCode status) => new(
        $"The address answered {(int)status} with a body that is not the Imagery server's.",
        "Check that the address is the Imagery server's and that nothing stands in between.",
        RefusalTypes.Internal);

    /// <remarks>A 404 of a proxy or of another program is not an answer about the work or the model, so the type decides, not the status.</remarks>
    private static bool IsAbsent(ImageryException refused) =>
        refused.StatusCode == HttpStatusCode.NotFound && string.Equals(refused.Refusal.Type, RefusalTypes.NotFound, StringComparison.Ordinal);

    /// <remarks>A refusal with a type of its own is an answer, whatever its status: a full disk (507) stays full however often it is asked.</remarks>
    private static bool IsOutage(Exception failure, CancellationToken cancellationToken) => failure switch
    {
        HttpRequestException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        ImageryException refused => refused.StatusCode >= HttpStatusCode.InternalServerError
                                    && string.Equals(refused.Refusal.Type, RefusalTypes.Internal, StringComparison.Ordinal),
        _ => false
    };

    private static ImageryException Gone(string error) =>
        new(HttpStatusCode.NotFound, new ImageryRefusal(error, "Ask for it again if it is still wanted.", RefusalTypes.NotFound));

    private static void ThrowIfTooLong(TimeSpan wait)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(wait, DrawingLimits.MostWait);
    }

    /// <remarks>Checked here and not left to the server: without a photo it would draw from the words alone, and nobody would hear why.</remarks>
    private static void ThrowIfNotPhotos(IReadOnlyList<ReadOnlyMemory<byte>> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);
        ArgumentOutOfRangeException.ThrowIfZero(photos.Count, nameof(photos));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(photos.Count, DrawingLimits.MostPhotos, nameof(photos));
    }

    private static string AddressOfDrawing(Guid id) => $"drawings/{id:D}";

    private static string AddressOfCutout(Guid id) => $"cutouts/{id:D}";

    private static string AddressOf(string model) => $"models/{Uri.EscapeDataString(model)}";
}
