using System.Text.Json.Serialization;

namespace Snail.Toolkit.Imagery.Drawings;

/// <summary>Who goes first when several drawings wait.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<Urgency>))]
public enum Urgency
{
    /// <summary>Background work: drawn when nothing else waits.</summary>
    [JsonStringEnumMemberName("low")]
    Low = 0,

    /// <summary>The usual order: by the time of asking.</summary>
    [JsonStringEnumMemberName("normal")]
    Normal = 1,

    /// <summary>A person is waiting: drawn before everything that is not urgent.</summary>
    [JsonStringEnumMemberName("high")]
    High = 2
}
