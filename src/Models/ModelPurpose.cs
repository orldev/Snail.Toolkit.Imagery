using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Models;

/// <summary>What a model is for.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModelPurpose>))]
public enum ModelPurpose
{
    /// <summary>It draws a picture from words alone.</summary>
    [JsonStringEnumMemberName("drawing")]
    Drawing = 0,

    /// <summary>It finds the subject of a picture, to cut it out of the background.</summary>
    [JsonStringEnumMemberName("subject")]
    Subject = 1,

    /// <summary>It finds the things inside boxes of a picture.</summary>
    [JsonStringEnumMemberName("boxes")]
    Boxes = 2,

    /// <summary>It draws a picture from photos and words about them.</summary>
    [JsonStringEnumMemberName("editing")]
    Editing = 3,

    /// <summary>It makes a picture larger and finds the details that were too small to see.</summary>
    [JsonStringEnumMemberName("enlarging")]
    Enlarging = 4,

    /// <summary>Something this client was not built with: the server is newer.</summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown = 5,

    /// <summary>It turns a picture into a vector that is near those of pictures like it.</summary>
    [JsonStringEnumMemberName("embedding")]
    Embedding = 6
}
