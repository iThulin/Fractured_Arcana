using Godot;
using System.Diagnostics;

// ExpeditionWindow3D.Performance.cs
// Opt-in per-feed timings in microseconds. Count managed bytes on the calling
// thread and explicit retirement requests, excluding recursive child deletion.
public partial class ExpeditionWindow3D
{
    private readonly bool _profile = OS.GetEnvironment("ASHFELD_PROFILE") == "1";
    private readonly System.Text.StringBuilder _stages = new();
    private long _startTicks, _lastTicks, _startBytes;
    private int _retired;
    private System.TimeSpan _pauseAtStart;

    internal void BeginFeed(string reason)
    {
        _movingMap = reason == "move";
        if (!_profile) return;
        _stages.Clear();
        _stages.Append(reason);
        _retired = 0;
        _pauseAtStart = System.GC.GetTotalPauseDuration();
        _startBytes = System.GC.GetAllocatedBytesForCurrentThread();
        _startTicks = _lastTicks = Stopwatch.GetTimestamp();
    }

    private void Stage(string name)
    {
        if (!_profile) return;
        long now = Stopwatch.GetTimestamp();
        _stages.Append(' ').Append(name).Append('=').Append((now - _lastTicks) * 1000000 / Stopwatch.Frequency);
        _lastTicks = Stopwatch.GetTimestamp();
    }

    internal void EndFeed()
    {
        if (!_profile) return;
        Stage("actors");
        long total = (Stopwatch.GetTimestamp() - _startTicks) * 1000000 / Stopwatch.Frequency;
        long bytes = System.GC.GetAllocatedBytesForCurrentThread() - _startBytes;
        long pause = (long)(System.GC.GetTotalPauseDuration() - _pauseAtStart).TotalMicroseconds;
        GD.Print($"ASH {_stages} total={total} bytes={bytes} frees={_retired} gc={pause} x={_party.X} y={_party.Y}");
    }

    private void Retire(Node node)
    {
        if (node == null) return;
        if (_profile) _retired++;
        node.QueueFree();
    }
}
