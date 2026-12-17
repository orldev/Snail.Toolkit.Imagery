using System.Text.Json.Serialization;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery.Http;

/// <summary>The generated JSON of everything this client reads and writes, so the types survive trimming.</summary>
/// <remarks>What a request leaves open is left out of it: to a server of an earlier version a null may be no value of the property.</remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    Converters =
    [
        typeof(StrictEnumConverter<DrawingState>),
        typeof(StrictEnumConverter<CutoutState>),
        typeof(StrictEnumConverter<EnlargementState>),
        typeof(StrictEnumConverter<Urgency>),
        typeof(PurposeConverter)
    ])]
[JsonSerializable(typeof(DrawingRequest))]
[JsonSerializable(typeof(DrawingReport))]
[JsonSerializable(typeof(CutoutRequest))]
[JsonSerializable(typeof(CutoutReport))]
[JsonSerializable(typeof(EnlargementRequest))]
[JsonSerializable(typeof(EnlargementReport))]
[JsonSerializable(typeof(EmbeddingRequest))]
[JsonSerializable(typeof(TextEmbeddingRequest))]
[JsonSerializable(typeof(EmbeddingReport))]
[JsonSerializable(typeof(IReadOnlyList<ImageryModel>))]
[JsonSerializable(typeof(ImageryModel))]
[JsonSerializable(typeof(ModelAddition))]
[JsonSerializable(typeof(IReadOnlyList<UnlistedModel>))]
[JsonSerializable(typeof(ImageryStatus))]
[JsonSerializable(typeof(ImageryError))]
internal sealed partial class ImageryJson : JsonSerializerContext;
