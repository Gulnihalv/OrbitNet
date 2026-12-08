namespace OrbitNet.Infrastructure.Indexing.EfDocs;

// / <summary>Git commit SHA'sını okur.</summary>
public static class GitCommitReader
{
    public static string? ReadCommitSha(string startDirectory)
    {
        var gitDir = FindGitDirectory(startDirectory);
        if (gitDir is null)
        {
            return null;
        }

        var headPath = Path.Combine(gitDir, "HEAD");
        if (!File.Exists(headPath))
        {
            return null;
        }

        var headContent = File.ReadAllText(headPath).Trim();
        if (string.IsNullOrEmpty(headContent))
        {
            return null;
        }

        // Detached HEAD: doğrudan commit SHA
        if (!headContent.StartsWith("ref:", StringComparison.Ordinal))
        {
            return headContent;
        }

        // Symbolic ref: "ref: refs/heads/main"
        var refName = headContent[4..].Trim();
        var refFilePath = Path.Combine(gitDir, refName.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(refFilePath))
        {
            var sha = File.ReadAllText(refFilePath).Trim();
            return string.IsNullOrEmpty(sha) ? null : sha;
        }

        // Sığ klon / paketlenmiş ref'ler: .git/packed-refs
        var packedRefsPath = Path.Combine(gitDir, "packed-refs");
        if (!File.Exists(packedRefsPath))
        {
            return null;
        }

        foreach (var rawLine in File.ReadLines(packedRefsPath))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == '#' || line[0] == '^')
            {
                continue;
            }

            var spaceIndex = line.IndexOf(' ');
            if (spaceIndex <= 0)
            {
                continue;
            }

            var sha = line[..spaceIndex];
            var packedRefName = line[(spaceIndex + 1)..].Trim();
            if (packedRefName.Equals(refName, StringComparison.Ordinal))
            {
                return sha;
            }
        }

        return null;
    }

    private static string? FindGitDirectory(string startDirectory)
    {
        var current = new DirectoryInfo(Path.GetFullPath(startDirectory));
        while (current is not null)
        {
            var candidate = Path.Combine(current.FullName, ".git");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            current = current.Parent;
        }

        return null;
    }
}