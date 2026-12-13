using OrbitNet.Infrastructure.Indexing.Reporting;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.Reporting;

public sealed class PercentilesTests
{
    [Fact]
    public void Calculate_EmptySequence_ReturnsAllZeros()
    {
        var result = Percentiles.Calculate([]);

        Assert.Equal(new Percentiles(0, 0, 0, 0, 0), result);
    }

    [Fact]
    public void Calculate_SingleElement_ReturnsSameValueForAllStats()
    {
        var result = Percentiles.Calculate([42]);

        Assert.Equal(42, result.Min);
        Assert.Equal(42, result.Median);
        Assert.Equal(42, result.P90);
        Assert.Equal(42, result.Max);
        Assert.Equal(42, result.Average);
    }

    [Fact]
    public void Calculate_EvenCount_ComputesAverageOfMiddleTwoForMedian()
    {
        var result = Percentiles.Calculate([40, 10, 30, 20]);

        Assert.Equal(10, result.Min);
        Assert.Equal(25.0, result.Median);
        Assert.Equal(40, result.P90);
        Assert.Equal(40, result.Max);
        Assert.Equal(25.0, result.Average);
    }

    [Fact]
    public void Calculate_TenSequentialValues_ComputesExpectedStats()
    {
        var result = Percentiles.Calculate([10, 2, 8, 4, 6, 1, 9, 3, 7, 5]);

        Assert.Equal(1, result.Min);
        Assert.Equal(5.5, result.Median);
        Assert.Equal(9, result.P90);
        Assert.Equal(10, result.Max);
        Assert.Equal(5.5, result.Average);
    }
}