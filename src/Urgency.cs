using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery;

/// <summary>Who goes first when several drawings and cutouts wait.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Urgency>))]
public enum Urgency
{
    /// <summary>Background work: done when nothing else waits.</summary>
    [JsonStringEnumMemberName("low")]
    Low = 0,

    /// <summary>The usual order: by the time of asking.</summary>
    [JsonStringEnumMemberName("normal")]
    Normal = 1,

    /// <summary>A person is waiting: done before everything that is not urgent.</summary>
    [JsonStringEnumMemberName("high")]
    High = 2
}
