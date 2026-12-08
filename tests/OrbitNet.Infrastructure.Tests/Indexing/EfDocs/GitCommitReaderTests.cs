using OrbitNet.Infrastructure.Indexing.EfDocs;
using Xunit;

namespace OrbitNet.Infrastructure.Tests.Indexing.EfDocs;

public sealed class GitCommitReaderTests : IDisposable
{
    private readonly string _tempRoot = Path.Combine(Path.GetTempPath(), $"orbitnet-git-{Guid.NewGuid():N}");

    public GitCommitReaderTests()
    {
        Directory.CreateDirectory(_tempRoot);
    }

    [Fact]
    public void ReadCommitSha_DetachedHead_ReturnsShaDirectly()
    {
        const string expectedSha = "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678";
        var gitDir = Directory.CreateDirectory(Path.Combine(_tempRoot, ".git")).FullName;
        File.WriteAllText(Path.Combine(gitDir, "HEAD"), $"{expectedSha}\n");

        var sha = GitCommitReader.ReadCommitSha(_tempRoot);

        Assert.Equal(expectedSha, sha);
    }

    [Fact]
    public void ReadCommitSha_SymbolicRefWithLooseRefFile_ReturnsSha()
    {
        const string expectedSha = "1111222233334444555566667777888899990000";
        var gitDir = Directory.CreateDirectory(Path.Combine(_tempRoot, ".git")).FullName;
        File.WriteAllText(Path.Combine(gitDir, "HEAD"), "ref: refs/heads/main\n");

        var refsHeadsDir = Directory.CreateDirectory(Path.Combine(gitDir, "refs", "heads")).FullName;
        File.WriteAllText(Path.Combine(refsHeadsDir, "main"), $"{expectedSha}\n");

        var sha = GitCommitReader.ReadCommitSha(_tempRoot);

        Assert.Equal(expectedSha, sha);
    }

    [Fact]
    public void ReadCommitSha_ShallowCloneWithPackedRefs_ReturnsSha()
    {
        const string expectedSha = "abcdef1234567890abcdef1234567890abcdef12";
        var gitDir = Directory.CreateDirectory(Path.Combine(_tempRoot, ".git")).FullName;
        File.WriteAllText(Path.Combine(gitDir, "HEAD"), "ref: refs/heads/main\n");

        const string packedRefs = """
            # pack-refs with: peeled fully-peeled sorted
            0000000000000000000000000000000000000001 refs/tags/v1.0
            ^0000000000000000000000000000000000000002
            abcdef1234567890abcdef1234567890abcdef12 refs/heads/main
            """;
        File.WriteAllText(Path.Combine(gitDir, "packed-refs"), packedRefs);

        var sha = GitCommitReader.ReadCommitSha(_tempRoot);

        Assert.Equal(expectedSha, sha);
    }

    [Fact]
    public void ReadCommitSha_FromNestedSubdirectory_FindsParentGitDirectory()
    {
        const string expectedSha = "9999888877776666555544443333222211110000";
        var gitDir = Directory.CreateDirectory(Path.Combine(_tempRoot, ".git")).FullName;
        File.WriteAllText(Path.Combine(gitDir, "HEAD"), expectedSha);

        var nestedDir = Directory.CreateDirectory(Path.Combine(_tempRoot, "entity-framework", "core")).FullName;

        var sha = GitCommitReader.ReadCommitSha(nestedDir);

        Assert.Equal(expectedSha, sha);
    }

    [Fact]
    public void ReadCommitSha_NoGitDirectory_ReturnsNull()
    {
        var isolatedDir = Directory.CreateDirectory(Path.Combine(_tempRoot, "no-git")).FullName;

        var sha = GitCommitReader.ReadCommitSha(isolatedDir);

        Assert.Null(sha);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }
}