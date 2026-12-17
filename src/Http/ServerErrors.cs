using System.Net;
using System.Text.Json;
using Snail.Toolkit.HttpBuilder.Extensions;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>What an answer without the thing asked for says: a refusal of the server, an outage, or something that is not the server at all.</summary>
internal static class ServerErrors
{
    /// <summary>The error <paramref name="exception"/> carries in its body.</summary>
    public static ImageryException Of(HttpBuilderException exception)
    {
        HttpStatusCode status = exception.StatusCode ?? HttpStatusCode.InternalServerError;

        return new ImageryException(status, ErrorIn(exception.Body) ?? Unreadable(status), exception);
    }

    /// <summary>A good status over a body that is not what was asked for.</summary>
    public static ImageryException OfUnreadable(Exception exception) => new(HttpStatusCode.OK, Unreadable(HttpStatusCode.OK), exception);

    /// <summary>What was waited for is no longer there: somebody else removed it.</summary>
    public static ImageryException Gone(string message) =>
        new(HttpStatusCode.NotFound, new ImageryError(message, "Ask for it again if it is still wanted.", ErrorTypes.NotFound));

    /// <summary>Whether the server says that it does not know the work, its file or the model.</summary>
    /// <remarks>A 404 of a proxy or of another program is not an answer about any of them, so the type decides, not the status.</remarks>
    public static bool IsAbsent(ImageryException exception) =>
        exception.StatusCode == HttpStatusCode.NotFound && string.Equals(exception.Error.Type, ErrorTypes.NotFound, StringComparison.Ordinal);

    /// <summary>Whether the server is down or breaking rather than refusing.</summary>
    /// <remarks>A refusal with a type of its own is an answer, whatever its status: a full disk (507) stays full however often it is asked.</remarks>
    public static bool IsOutage(ImageryException exception) =>
        exception.StatusCode >= HttpStatusCode.InternalServerError && string.Equals(exception.Error.Type, ErrorTypes.Internal, StringComparison.Ordinal);

    /// <summary>Whether the server has no room for the work at this moment and will have it later.</summary>
    public static bool IsBusy(ImageryException exception) => string.Equals(exception.Error.Type, ErrorTypes.Busy, StringComparison.Ordinal);

    private static ImageryError? ErrorIn(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;

        try
        {
            return JsonSerializer.Deserialize(body, ImageryJson.Default.ImageryError);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static ImageryError Unreadable(HttpStatusCode status) => new(
        $"The address answered {(int)status} with a body that is not the Imagery server's.",
        "Check that the address is the Imagery server's and that nothing stands in between.",
        ErrorTypes.Internal);
}
