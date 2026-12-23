using AwAUI.UI;
using AwScope.Core;

namespace AwScope.Desktop;

/// <summary>Reactive capture history plus the currently analysed record.</summary>
public sealed class CaptureStore
{
    readonly State<IReadOnlyList<CaptureRecord>> _captures = new(Array.Empty<CaptureRecord>());
    readonly State<CaptureRecord?> _active = new((CaptureRecord?)null);

    public IReadOnlyList<CaptureRecord> Captures => _captures.Value;
    public CaptureRecord? ActiveCapture => _active.Value;

    /// <summary>Changes whenever a row is edited in place (renamed / note changed).</summary>
    public State<int> Revision { get; } = new(0);

    public void Add(CaptureRecord record)
    {
        var next = new List<CaptureRecord>(_captures.Value.Count + 1) { record };
        next.AddRange(_captures.Value);
        if (next.Count > ScopeOptions.HistoryLimit)
            next.RemoveRange(ScopeOptions.HistoryLimit, next.Count - ScopeOptions.HistoryLimit);
        _captures.Value = next;
        _active.Value = record;
    }

    public void SetActive(CaptureRecord? record) => _active.Value = record;

    public int RemoveMany(IEnumerable<CaptureRecord> records)
    {
        var ids = records.Select(r => r.Id).ToHashSet();
        var next = _captures.Value.Where(r => !ids.Contains(r.Id)).ToList();
        int removed = _captures.Value.Count - next.Count;
        if (removed == 0) return 0;
        _captures.Value = next;
        var active = _active.Value;
        if (active is not null && ids.Contains(active.Id))
            _active.Value = next.Count > 0 ? next[0] : null;
        return removed;
    }

    public void ReplaceAll(IReadOnlyList<CaptureRecord> records)
    {
        _captures.Value = records.ToArray();
        _active.Value = records.Count > 0 ? records[0] : null;
    }

    public void Clear()
    {
        _captures.Value = Array.Empty<CaptureRecord>();
        _active.Value = null;
    }

    /// <summary>Called by editable DataGrid columns after mutating a record in place.</summary>
    public void NotifyRowsEdited() => Revision.Value++;
}
