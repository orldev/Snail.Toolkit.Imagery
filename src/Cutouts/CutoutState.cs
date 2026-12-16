using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Cutouts;

/// <summary>Where a cutout stands.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CutoutState>))]
public enum CutoutState
{
    /// <summary>Accepted, and others come before it.</summary>
    [JsonStringEnumMemberName("waiting")]
    Waiting = 0,

    /// <summary>Being cut now.</summary>
    [JsonStringEnumMemberName("cutting")]
    Cutting = 1,

    /// <summary>Finished: its silhouettes can be read.</summary>
    [JsonStringEnumMemberName("cut")]
    Cut = 2,

    /// <summary>Finished without silhouettes: <see cref="CutoutReport.Failure"/> says why.</summary>
    [JsonStringEnumMemberName("failed")]
    Failed = 3
}
