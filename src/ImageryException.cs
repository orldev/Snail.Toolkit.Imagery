using System.Net;

namespace Snail.Toolkit.Imagery;

/// <summary>The server answered with a refusal, or with a body this client cannot read.</summary>
/// <remarks>A server that does not answer at all stays an <see cref="HttpRequestException"/>, and one that answers too late an <see cref="OperationCanceledException"/>.</remarks>
public sealed class ImageryException(HttpStatusCode statusCode, ImageryError error, Exception? innerException = null)
    : Exception(error.Message, innerException)
{
    /// <summary>HTTP status of the answer.</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;

    /// <summary>What the server said.</summary>
    public ImageryError Error { get; } = error;
}
