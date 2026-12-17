using System.Text.Json.Serialization;
using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;

namespace Snail.Toolkit.Imagery.History;

/// <summary>What was done to make the pictures of an entry.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<WorkKind>))]
public enum WorkKind
{
    /// <summary>They were drawn from words alone, by <see cref="IDrawings.DrawAsync"/>.</summary>
    [JsonStringEnumMemberName("drawing")]
    Drawing = 0,

    /// <summary>They were drawn from photos and words about them, by <see cref="IDrawings.EditAsync"/>.</summary>
    [JsonStringEnumMemberName("editing")]
    Editing = 1,

    /// <summary>They were cut out of a picture, by <see cref="ICutouts.CutOutAsync"/>.</summary>
    [JsonStringEnumMemberName("cutout")]
    Cutout = 2,

    /// <summary>A picture was made larger, by <see cref="IEnlargements.EnlargeAsync"/>.</summary>
    [JsonStringEnumMemberName("enlargement")]
    Enlargement = 3
}
