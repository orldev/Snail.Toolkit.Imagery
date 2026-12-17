using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>Reads a value by its word alone.</summary>
/// <remarks>The converter of the type takes a number as well, and a state of 9 is neither waiting nor drawing, so it would read as finished.</remarks>
internal sealed class StrictEnumConverter<T>() : JsonStringEnumConverter<T>(namingPolicy: null, allowIntegerValues: false)
    where T : struct, Enum;
