using Snail.Toolkit.Imagery.Cutouts;
using Snail.Toolkit.Imagery.Drawings;
using Snail.Toolkit.Imagery.Enlargements;

namespace Snail.Toolkit.Imagery.History;

/// <summary>Where a program keeps how its finished work was done: a database, a file, whatever it has.</summary>
/// <remarks>
/// The server forgets work soon after it is finished. A program that wants to know later registers a store of its own, and the client
/// hands it an entry after every <see cref="IDrawings.DrawAsync"/>, <see cref="IDrawings.EditAsync"/>, <see cref="ICutouts.CutOutAsync"/> and
/// <see cref="IEnlargements.EnlargeAsync"/> that ended with pictures. Without a store nothing is kept. An embedding makes no picture and has no entry.
/// </remarks>
public interface IHistoryStore
{
    /// <summary>Keeps an entry.</summary>
    /// <remarks>A failure is logged and goes no further: the pictures are made, and their caller gets them in any case.</remarks>
    /// <param name="entry">The finished work.</param>
    /// <param name="cancellationToken">The token of the call the work was asked with.</param>
    Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken);
}
