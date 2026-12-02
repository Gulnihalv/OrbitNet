using System.Reflection;

namespace OrbitNet.Core.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Core_DoesNotReference_Infrastructure()
    {
        var core = Assembly.Load("OrbitNet.Core");

        var referenced = core.GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        Assert.DoesNotContain("OrbitNet.Infrastructure", referenced);
        Assert.DoesNotContain("OrbitNet.Api", referenced);
        Assert.DoesNotContain("OrbitNet.Indexer", referenced);
    }
}
