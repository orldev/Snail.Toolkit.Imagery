using System.Text.Json;
using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Models;

/// <summary>Reads a purpose, and one this client was not built with as <see cref="ModelPurpose.Unknown"/>.</summary>
/// <remarks>A newer server may have models for what this client cannot ask for; refused, one of them would hide all the others.</remarks>
internal sealed class PurposeConverter : JsonConverter<ModelPurpose>
{
    private const string Drawing = "drawing";

    private const string Subject = "subject";

    private const string Boxes = "boxes";

    private const string Editing = "editing";

    private const string Enlarging = "enlarging";

    private const string Embedding = "embedding";

    /// <inheritdoc/>
    public override ModelPurpose Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("The purpose of a model is a word.");

        return reader.GetString() switch
        {
            Drawing => ModelPurpose.Drawing,
            Subject => ModelPurpose.Subject,
            Boxes => ModelPurpose.Boxes,
            Editing => ModelPurpose.Editing,
            Enlarging => ModelPurpose.Enlarging,
            Embedding => ModelPurpose.Embedding,
            _ => ModelPurpose.Unknown
        };
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, ModelPurpose value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value switch
        {
            ModelPurpose.Drawing => Drawing,
            ModelPurpose.Subject => Subject,
            ModelPurpose.Boxes => Boxes,
            ModelPurpose.Editing => Editing,
            ModelPurpose.Enlarging => Enlarging,
            ModelPurpose.Embedding => Embedding,
            _ => "unknown"
        });
}
