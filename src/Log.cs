using Microsoft.Extensions.Logging;

namespace Snail.Toolkit.Imagery;

/// <summary>What the client says about a server that stopped answering, came back or is busy.</summary>
/// <remarks>Once per silence or busy time and not per try: a minute of patience is thirty tries. A server that stays silent is the caller's exception.</remarks>
internal static partial class Log
{
    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "The Imagery server does not answer, asking again for up to {Patience}: {Reason}")]
    internal static partial void WentSilent(ILogger logger, TimeSpan patience, string reason);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "The Imagery server answers again after {Silence}")]
    internal static partial void CameBack(ILogger logger, TimeSpan silence);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "The Imagery server is busy, asking again until it is free: {Reason}")]
    internal static partial void IsBusy(ILogger logger, string reason);
}
