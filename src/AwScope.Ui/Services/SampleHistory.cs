using AwAUI.Charts;

namespace AwScope.Desktop;

/// <summary>Fixed-capacity rolling history of (time, voltage) pairs addressed by absolute index.</summary>
internal sealed class SampleHistory
{
    readonly double[] _x;
    readonly double[] _y;
    int _start;

    public SampleHistory(int capacity)
    {
        _x = new double[capacity];
        _y = new double[capacity];
    }

    public int Count { get; private set; }
    public long Total { get; private set; }
    public double LastY => Count > 0 ? _y[Index(Count - 1)] : 0.0;

    int Index(int offset) => (_start + offset) % _x.Length;

    public void Add(double x, double y)
    {
        if (Count < _x.Length)
        {
            int idx = Index(Count);
            _x[idx] = x;
            _y[idx] = y;
            Count++;
        }
        else
        {
            _x[_start] = x;
            _y[_start] = y;
            _start = (_start + 1) % _x.Length;
        }
        Total++;
    }

    public void Clear()
    {
        _start = 0;
        Count = 0;
        Total = 0;
    }

    public bool TryGet(long absoluteIndex, out double x, out double y)
    {
        long baseIndex = Total - Count;
        if (absoluteIndex < baseIndex || absoluteIndex >= Total)
        {
            x = 0;
            y = 0;
            return false;
        }
        int idx = Index((int)(absoluteIndex - baseIndex));
        x = _x[idx];
        y = _y[idx];
        return true;
    }

    public void CopyLastTo(RingBufferSeries ring, int count)
    {
        ring.Clear();
        int n = Math.Min(count, Count);
        int begin = Count - n;
        for (int i = begin; i < Count; i++)
        {
            int idx = Index(i);
            ring.Add(_x[idx], _y[idx]);
        }
    }

    public void CopyLastY(int count, double[] destination)
    {
        int n = Math.Min(count, Count);
        int begin = Count - n;
        for (int i = 0; i < n; i++)
            destination[i] = _y[Index(begin + i)];
    }
}
