using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>Where a drawing stands.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DrawingState>))]
public enum DrawingState
{
    /// <summary>Accepted, and others are drawn before it.</summary>
    [JsonStringEnumMemberName("waiting")]
    Waiting = 0,

    /// <summary>Being drawn now.</summary>
    [JsonStringEnumMemberName("drawing")]
    Drawing = 1,

    /// <summary>Finished: its pictures can be read.</summary>
    [JsonStringEnumMemberName("drawn")]
    Drawn = 2,

    /// <summary>Finished without pictures: <see cref="DrawingReport.Failure"/> says why.</summary>
    [JsonStringEnumMemberName("failed")]
    Failed = 3
}
