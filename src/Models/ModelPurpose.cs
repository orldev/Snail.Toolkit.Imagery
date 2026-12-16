using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Models;

/// <summary>What a model is for.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModelPurpose>))]
public enum ModelPurpose
{
    /// <summary>It draws a picture from words.</summary>
    [JsonStringEnumMemberName("drawing")]
    Drawing = 0,

    /// <summary>It finds the subject of a picture, to cut it out of the background.</summary>
    [JsonStringEnumMemberName("subject")]
    Subject = 1,

    /// <summary>It finds the things inside boxes of a picture.</summary>
    [JsonStringEnumMemberName("boxes")]
    Boxes = 2,

    /// <summary>Something this client was not built with: the server is newer.</summary>
    [JsonStringEnumMemberName("unknown")]
    Unknown = 3
}
