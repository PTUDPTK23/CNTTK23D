using System.Collections.Concurrent;

public sealed class SubmissionStore
{
    private int _lastId = 1000;
    private readonly ConcurrentDictionary<int, string> _statuses = new();

    public int NextId() => Interlocked.Increment(ref _lastId);
    public void MarkProcessing(int id) => _statuses[id] = "Processing";
    public string? GetStatus(int id) => _statuses.GetValueOrDefault(id);
    // shortcut: bo nho mat khi API khoi dong lai; dung CSDL khi can luu lau dai.
}
