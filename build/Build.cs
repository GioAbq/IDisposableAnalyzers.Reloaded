using System.Linq;
using System.Text.RegularExpressions;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.ProjectModel;
using Nuke.Common.Tooling;
using Nuke.Common.Tools.DotNet;
using Serilog;
using static Nuke.Common.Tools.DotNet.DotNetTasks;
using static Nuke.Common.Tools.Git.GitTasks;

class Build : NukeBuild
{
    public static int Main() => Execute<Build>(x => x.Pack);

    [Parameter("Configuration to build - 'Debug' (local) or 'Release' (server)")]
    readonly Configuration Configuration = IsLocalBuild ? Configuration.Debug : Configuration.Release;

    [Parameter("NuGet API key used by the Publish target"), Secret]
    readonly string NuGetApiKey = null!;

    [Solution(GenerateProjects = false)]
    readonly Solution Solution = null!;

    AbsolutePath ArtifactsDirectory => RootDirectory / "artifacts";

    Project AnalyzerProject => Solution.GetProject("IDisposableAnalyzers");

    // The next stable version (MajorMinorPatch) as computed by GitVersion.MsBuild on the analyzer project.
    // Reused here so the Tag target does not need a second GitVersion installation.
    string MajorMinorPatch => DotNet(
            $"msbuild \"{AnalyzerProject.Path}\" -restore -t:GetVersion -getProperty:GitVersion_MajorMinorPatch",
            logOutput: false)
        .Select(x => x.Text.Trim())
        .Last(x => Regex.IsMatch(x, @"^\d+\.\d+\.\d+$"));

    Target Clean => _ => _
        .Executes(() => ArtifactsDirectory.CreateOrCleanDirectory());

    Target Restore => _ => _
        .Executes(() => DotNetRestore(s => s.SetProjectFile(Solution)));

    Target Compile => _ => _
        .DependsOn(Restore)
        .Executes(() => DotNetBuild(s => s
            .SetProjectFile(Solution)
            .SetConfiguration(Configuration)
            .EnableNoRestore()));

    Target Test => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            foreach (var project in Solution.AllProjects
                         .Where(p => p.Name is "IDisposableAnalyzers.Test" or "IDisposableAnalyzers.Tests.Web"))
            {
                DotNetTest(s => s
                    .SetProjectFile(project)
                    .SetConfiguration(Configuration)
                    .EnableNoBuild());
            }
        });

    Target Pack => _ => _
        .DependsOn(Test)
        .Executes(() => DotNetPack(s => s
            .SetProject(AnalyzerProject)
            .SetConfiguration(Configuration)
            .SetOutputDirectory(ArtifactsDirectory)
            .EnableNoBuild()));

    // Prints the version the Tag target would use. Read-only, safe to run anytime.
    Target Version => _ => _
        .Executes(() => Log.Information("Next release tag: v{Version}", MajorMinorPatch));

    // Creates and pushes the vX.Y.Z tag from GitVersion. Pushing the tag triggers the Release
    // workflow, which runs Publish. Run this deliberately to cut a release.
    Target Tag => _ => _
        .Executes(() =>
        {
            var tag = $"v{MajorMinorPatch}";
            Git($"tag {tag}");
            Git($"push origin {tag}");
            Log.Information("Tagged and pushed {Tag}; the Release workflow will publish it.", tag);
        });

    // Pushes the packed analyzer to nuget.org. Invoked by the Release workflow on a vX.Y.Z tag.
    Target Publish => _ => _
        .DependsOn(Pack)
        .Requires(() => NuGetApiKey)
        .Executes(() =>
        {
            foreach (var package in ArtifactsDirectory.GlobFiles("*.nupkg"))
            {
                DotNetNuGetPush(s => s
                    .SetTargetPath(package)
                    .SetSource("https://api.nuget.org/v3/index.json")
                    .SetApiKey(NuGetApiKey)
                    .EnableSkipDuplicate());
            }
        });
}
