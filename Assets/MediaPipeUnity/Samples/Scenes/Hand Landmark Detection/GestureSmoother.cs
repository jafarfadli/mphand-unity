using System.Collections.Generic;

public class GestureSmoother
{
    readonly int _window;
    readonly Queue<int> _buf = new Queue<int>();
    public GestureSmoother(int window = 5) { _window = window; }

    public int Push(int value)
    {
        _buf.Enqueue(value);
        while (_buf.Count > _window) _buf.Dequeue();

        var count = new Dictionary<int, int>();
        int best = value, bestC = 0;
        foreach (var v in _buf)
        {
            count[v] = count.TryGetValue(v, out var c) ? c + 1 : 1;
            if (count[v] > bestC) { bestC = count[v]; best = v; }
        }
        return best; // nilai yang paling sering muncul di N frame terakhir
    }
}