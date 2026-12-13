namespace OrbitNet.Infrastructure.Indexing.Reporting;

/// <summary>
/// Bu sınıf ile metnin anlamsal olarak doğru ayrılıp ayrılmadığını kontrol ediyoruz.
/// </summary>
public sealed record Percentiles(int Min, double Median, int P90, int Max, double Average)
{
    public static Percentiles Calculate(IEnumerable<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var sorted = values.Order().ToArray();
        var n = sorted.Length;
        if (n == 0)
        {
            return new Percentiles(0, 0, 0, 0, 0);
        }

        var min = sorted[0];
        var max = sorted[^1];
        var average = Math.Round(sorted.Average(), 1);
        var median = n % 2 == 1
            ? sorted[n / 2]
            : (sorted[n / 2 - 1] + sorted[n / 2]) / 2.0;

        var p90Index = (int)Math.Ceiling(0.90 * n) - 1;
        var p90 = sorted[Math.Clamp(p90Index, 0, n - 1)];

        return new Percentiles(min, median, p90, max, average);
    }
}