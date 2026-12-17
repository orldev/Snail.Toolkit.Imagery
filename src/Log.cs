using Microsoft.Extensions.Logging;
using Snail.Toolkit.Imagery.History;

namespace Snail.Toolkit.Imagery;

/// <summary>What the client says about a server that stopped answering, came back or is busy, and about a history that cannot be kept.</summary>
/// <remarks>Once per silence or busy time and not per try: a minute of them is thirty. A server that stays silent is the caller's exception.</remarks>
internal static partial class Log
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "The Imagery server does not answer, asking again for up to {RetryTimeout}: {Reason}")]
    internal static partial void WentSilent(ILogger logger, TimeSpan retryTimeout, string reason);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "The Imagery server answers again after {Silence}")]
    internal static partial void CameBack(ILogger logger, TimeSpan silence);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "The Imagery server is busy, asking again until it is free: {Reason}")]
    internal static partial void IsBusy(ILogger logger, string reason);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "The {Kind} {Id} is finished, and the history store failed to keep it")]
    internal static partial void NotRecorded(ILogger logger, WorkKind kind, Guid id, Exception failure);
}
