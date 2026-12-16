using System.Text.Json.Serialization;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary>The generated JSON of everything this client reads and writes, so the types survive trimming.</summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    Converters = [typeof(WordConverter<DrawingState>), typeof(WordConverter<CutoutState>), typeof(WordConverter<Urgency>), typeof(PurposeConverter)])]
[JsonSerializable(typeof(DrawingRequest))]
[JsonSerializable(typeof(DrawingReport))]
[JsonSerializable(typeof(CutoutRequest))]
[JsonSerializable(typeof(CutoutReport))]
[JsonSerializable(typeof(IReadOnlyList<ImageryModel>))]
[JsonSerializable(typeof(ImageryModel))]
[JsonSerializable(typeof(ImageryStatus))]
[JsonSerializable(typeof(ImageryRefusal))]
internal sealed partial class ImageryJson : JsonSerializerContext;
