using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Enlargements;

/// <summary>Where an enlargement stands.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EnlargementState>))]
public enum EnlargementState
{
    /// <summary>Accepted, and others come before it.</summary>
    [JsonStringEnumMemberName("waiting")]
    Waiting = 0,

    /// <summary>Being enlarged now.</summary>
    [JsonStringEnumMemberName("enlarging")]
    Enlarging = 1,

    /// <summary>Finished: the larger picture can be read.</summary>
    [JsonStringEnumMemberName("enlarged")]
    Enlarged = 2,

    /// <summary>Finished without a picture: <see cref="EnlargementReport.Failure"/> says why.</summary>
    [JsonStringEnumMemberName("failed")]
    Failed = 3
}
