using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Embeddings;
using Snail.Toolkit.Imagery.Enlargements;
using Snail.Toolkit.Imagery.Models;

namespace Snail.Toolkit.Imagery;

/// <summary>The picture server: its drawings, cutouts, enlargements and embeddings, its models and its state.</summary>
/// <remarks>
/// A refusal is an <see cref="ImageryException"/>. The client picks the id of a piece of work, so asking again after a
/// lost answer finds the first one instead of starting a second.
/// </remarks>
public interface IImageryClient
{
    /// <summary>Pictures drawn from words or from photos.</summary>
    IDrawings Drawings { get; }

    /// <summary>Things cut out of pictures.</summary>
    ICutouts Cutouts { get; }

    /// <summary>Pictures made larger.</summary>
    IEnlargements Enlargements { get; }

    /// <summary>Pictures turned into vectors, to compare them and search among them.</summary>
    IEmbeddings Embeddings { get; }

    /// <summary>The models that do the work.</summary>
    IModels Models { get; }

    /// <summary>The state of the server.</summary>
    Task<ImageryStatus> GetStatusAsync(CancellationToken cancellationToken = default);
}
