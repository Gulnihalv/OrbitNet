using System.Reflection;
using System.Xml.Linq;

namespace OrbitNet.Core.Tests;

public class ArchitectureTests
{
    private static readonly string[] ForbiddenProjects =
    [
        "OrbitNet.Infrastructure",
        "OrbitNet.Api",
        "OrbitNet.Indexer",
    ];

    [Fact]
    public void Core_Csproj_DoesNotReference_OuterProjects()
    {
        // Derleyici kullanılmayan referansı assembly'ye yazmadığı için
        // asıl kontrol proje dosyasındaki ProjectReference'lar üzerinden yapılır.
        var csproj = XDocument.Load(FindCoreCsproj());

        var referenced = csproj.Descendants("ProjectReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .Select(path => Path.GetFileNameWithoutExtension(path.Replace('\\', '/')))
            .ToList();

        foreach (var forbidden in ForbiddenProjects)
        {
            Assert.DoesNotContain(forbidden, referenced);
        }
    }

    [Fact]
    public void Core_Assembly_DoesNotReference_OuterAssemblies()
    {
        var referenced = Assembly.Load("OrbitNet.Core")
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        foreach (var forbidden in ForbiddenProjects)
        {
            Assert.DoesNotContain(forbidden, referenced);
        }
    }

    private static string FindCoreCsproj()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "OrbitNet.slnx")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var path = Path.Combine(dir.FullName, "src", "OrbitNet.Core", "OrbitNet.Core.csproj");
        Assert.True(File.Exists(path), $"Core.csproj bulunamadı: {path}");
        return path;
    }
}
