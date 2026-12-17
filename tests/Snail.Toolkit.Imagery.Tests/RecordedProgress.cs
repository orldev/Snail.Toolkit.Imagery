namespace Snail.Toolkit.Imagery.Tests;

/// <summary>Keeps everything it is told, in its order.</summary>
internal sealed class RecordedProgress<T> : IProgress<T>
{
    public List<T> Reports { get; } = [];

    public void Report(T value) => Reports.Add(value);
}
