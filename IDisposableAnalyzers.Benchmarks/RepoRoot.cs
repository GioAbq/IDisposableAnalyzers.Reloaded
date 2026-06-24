namespace IDisposableAnalyzers.Benchmarks;

using System;
using System.IO;
using System.Linq;

/// <summary>
/// Locates the repository root and project files without depending on a *.sln file
/// (the solution was migrated to the *.slnx format, which Gu.Roslyn.Asserts does not find).
/// </summary>
internal static class RepoRoot
{
    internal static DirectoryInfo Directory { get; } = Find();

    internal static FileInfo Csproj(string name) =>
        Directory.EnumerateFiles(name, SearchOption.AllDirectories)
                 .First(f => !f.FullName.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
                             !f.FullName.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static DirectoryInfo Find()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is { })
        {
            if (dir.EnumerateFiles("*.slnx").Any() || dir.EnumerateFiles("*.sln").Any())
            {
                return dir;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not find the repository root (a *.slnx or *.sln) above " + AppContext.BaseDirectory);
    }
}
