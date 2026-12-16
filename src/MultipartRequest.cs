using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Snail.Toolkit.Imagery;

/// <summary>The form work that begins with files is asked for in: the request as JSON, then the files.</summary>
internal static class MultipartRequest
{
    /// <summary>The form; it disposes of its parts.</summary>
    /// <param name="request">What to do with the files.</param>
    /// <param name="shape">How the request is written.</param>
    /// <param name="part">What the server calls each file.</param>
    /// <param name="files">The files, in their order.</param>
    public static MultipartFormDataContent Of<TRequest>(TRequest request, JsonTypeInfo<TRequest> shape, string part, params ReadOnlySpan<ReadOnlyMemory<byte>> files)
    {
        ByteArrayContent words = new(JsonSerializer.SerializeToUtf8Bytes(request, shape));
        words.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        MultipartFormDataContent form = new() { { words, "request" } };

        foreach (ReadOnlyMemory<byte> bytes in files)
        {
            ReadOnlyMemoryContent file = new(bytes);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, part, part);
        }

        return form;
    }
}
