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
    /// <remarks>
    /// A failure is logged and goes no further: the pictures are made, and their caller gets them in any case. Works that end side by
    /// side are handed over side by side, so a store that shares what takes one call at a time, as a DbContext does, loses entries.
    /// </remarks>
    /// <param name="entry">The finished work.</param>
    /// <param name="cancellationToken">Cancelled once the keeping has taken 30 seconds; cancelling the call the work was asked with does not stop it.</param>
    Task AddAsync(HistoryEntry entry, CancellationToken cancellationToken);
}
