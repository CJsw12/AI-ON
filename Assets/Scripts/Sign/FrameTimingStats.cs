using System;

public sealed class FrameTimingStats
{
    readonly double[] values;
    double[] sorted;
    int next, count;
    double sum;
    public long FrameCount { get; private set; }
    public int Count => count;
    public double Average => count == 0 ? 0 : sum / count;
    public double Maximum { get { if (count == 0) return 0; double max = values[0]; for (int i = 1; i < count; i++) max = Math.Max(max, values[i]); return max; } }
    public double Median { get { GetPercentiles(out double median, out _); return median; } }
    public double Percentile95 { get { GetPercentiles(out _, out double p95); return p95; } }
    public void GetPercentiles(out double median, out double percentile95)
    {
        if (count == 0) { median = 0; percentile95 = 0; return; }
        if (sorted == null) sorted = new double[values.Length];
        Array.Copy(values, sorted, count);
        Array.Sort(sorted, 0, count);
        median = count % 2 == 1 ? sorted[count / 2] : (sorted[count / 2 - 1] + sorted[count / 2]) / 2;
        percentile95 = sorted[(int)Math.Ceiling(0.95 * count) - 1];
    }
    public FrameTimingStats(int capacity) { if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity)); values = new double[capacity]; }
    public void Add(double milliseconds) { if (count == values.Length) sum -= values[next]; else count++; values[next] = milliseconds; sum += milliseconds; next = (next + 1) % values.Length; FrameCount++; }
}
