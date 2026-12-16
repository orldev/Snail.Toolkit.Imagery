using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;
using Snail.Toolkit.HttpBuilder.Extensions;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary><see cref="IImageryClient"/> over one <see cref="HttpClient"/> configured by AddImagery.</summary>
/// <remarks>
/// The transport is <see cref="TypedHttpClientBase"/>, shared with the other toolkit clients; its
/// <see cref="HttpBuilderException"/> is translated here and never surfaces.
/// </remarks>
public sealed class ImageryClient(HttpClient http, IOptions<ImageryOptions> options, TimeProvider? time = null)
    : TypedHttpClientBase(http), IImageryClient
{
    private static readonly TimeSpan PauseBetweenTries = TimeSpan.FromSeconds(2);

    /// <remarks>Short of the most the server holds an answer: between two answers nobody hears how far a download is.</remarks>
    private static readonly TimeSpan PauseOfProgress = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan RemovalTimeout = TimeSpan.FromSeconds(5);

    private readonly TimeProvider _time = time ?? TimeProvider.System;

    /// <inheritdoc/>
    public async Task<DrawingReport> DrawAsync(DrawingRequest request, IProgress<DrawingReport>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Guid id = Guid.CreateVersion7();

        try
        {
            DrawingReport report = await StartDrawingAsync(id, request, cancellationToken).ConfigureAwait(false);
            progress?.Report(report);

            while (report.State is DrawingState.Waiting or DrawingState.Drawing)
            {
                report = await FindPatientlyAsync(id, cancellationToken).ConfigureAwait(false);
                progress?.Report(report);
            }

            return report;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await RemoveQuietlyAsync(id).ConfigureAwait(false);

            throw;
        }
    }

    /// <inheritdoc/>
    public Task<DrawingReport> StartDrawingAsync(Guid id, DrawingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ReadAsync(Put(AddressOf(id)).AsJson(request, ImageryJson.Default.DrawingRequest), ImageryJson.Default.DrawingReport, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<DrawingReport?> FindDrawingAsync(Guid id, TimeSpan wait = default, CancellationToken cancellationToken = default)
    {
        ThrowIfTooLong(wait);

        return await FindAsync(AddressOf(id), wait, ImageryJson.Default.DrawingReport, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<byte[]?> ReadPictureAsync(Guid id, int number, PictureForm form = PictureForm.Original, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);

        string address = string.Create(CultureInfo.InvariantCulture, $"{AddressOf(id)}/pictures/{number}");

        try
        {
            using HttpResponseMessage response = await SendAsync(Get(form == PictureForm.Preview ? $"{address}/preview" : address), cancellationToken).ConfigureAwait(false);

            return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ImageryException refused) when (IsAbsent(refused))
        {
            return null;
        }
    }

    /// <inheritdoc/>
    public Task<bool> TryRemoveDrawingAsync(Guid id, CancellationToken cancellationToken = default) =>
        TryRemoveAsync(Delete(AddressOf(id)), cancellationToken);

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
        ImageryModel model = await StartInstallingModelAsync(name, cancellationToken).ConfigureAwait(false);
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

    /// <remarks>A removed drawing is a refusal rather than null: somebody else removed what this call waits for.</remarks>
    private async Task<DrawingReport> FindPatientlyAsync(Guid id, CancellationToken cancellationToken) =>
        await AskPatientlyAsync(() => FindDrawingAsync(id, DrawingLimits.MostWait, cancellationToken), cancellationToken).ConfigureAwait(false)
        ?? throw Gone($"The drawing {id} was removed before it was finished.");

    private async Task<ImageryModel> FindPatientlyAsync(string name, CancellationToken cancellationToken) =>
        await AskPatientlyAsync(() => FindModelAsync(name, PauseOfProgress, cancellationToken), cancellationToken).ConfigureAwait(false)
        ?? throw Gone($"The server no longer knows the model '{name}'.");

    private async Task<T> AskPatientlyAsync<T>(Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        long since = _time.GetTimestamp();

        while (true)
        {
            try
            {
                return await ask().ConfigureAwait(false);
            }
            catch (Exception failure) when (IsOutage(failure, cancellationToken) && _time.GetElapsedTime(since) < options.Value.Patience)
            {
                await Task.Delay(PauseBetweenTries, _time, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <remarks>The caller has already given up: a server that does not answer now forgets the drawing by itself later.</remarks>
    private async Task RemoveQuietlyAsync(Guid id)
    {
        using CancellationTokenSource limit = new(RemovalTimeout);

        try
        {
            await TryRemoveDrawingAsync(id, limit.Token).ConfigureAwait(false);
        }
        catch (Exception failure) when (failure is HttpRequestException or OperationCanceledException or ImageryException)
        {
            return;
        }
    }

    private async Task<T?> FindAsync<T>(string address, TimeSpan wait, JsonTypeInfo<T> shape, CancellationToken cancellationToken)
        where T : class
    {
        string? seconds = wait == TimeSpan.Zero ? null : wait.TotalSeconds.ToString(CultureInfo.InvariantCulture);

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

    /// <remarks>A 404 of a proxy or of another program is not an answer about the drawing or the model, so the type decides, not the status.</remarks>
    private static bool IsAbsent(ImageryException refused) =>
        refused.StatusCode == HttpStatusCode.NotFound && string.Equals(refused.Refusal.Type, RefusalTypes.NotFound, StringComparison.Ordinal);

    private static bool IsOutage(Exception failure, CancellationToken cancellationToken) => failure switch
    {
        HttpRequestException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        ImageryException refused => refused.StatusCode >= HttpStatusCode.InternalServerError,
        _ => false
    };

    private static ImageryException Gone(string error) =>
        new(HttpStatusCode.NotFound, new ImageryRefusal(error, "Ask for it again if it is still wanted.", RefusalTypes.NotFound));

    private static void ThrowIfTooLong(TimeSpan wait)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wait, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(wait, DrawingLimits.MostWait);
    }

    private static string AddressOf(Guid id) => $"drawings/{id:D}";

    private static string AddressOf(string model) => $"models/{Uri.EscapeDataString(model)}";
}
