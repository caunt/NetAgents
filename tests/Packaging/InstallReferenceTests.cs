using System.Security;

namespace NetAgents.Analyzers.Tests.Packaging;

/// <summary>
/// Verifies the package references that <c>INSTALL.md</c> tells an agent to add, taken from its text.
/// </summary>
public sealed class InstallReferenceTests
{
    /// <summary>
    /// Verifies a project whose versions are managed centrally and one that opts out of them, both under one
    /// <c>Directory.Build.props</c>, each restore the package once and load its analyzers, checked as <c>INSTALL.md</c>
    /// checks them: once for each framework a <c>TargetFrameworks</c> list names, even a single one.
    /// </summary>
    [Fact]
    public async Task ReachesProjectsWithAndWithoutCentralVersions()
    {
        DirectoryInfo workspace = Directory.CreateTempSubdirectory(prefix: "netagents-install-references-");

        try
        {
            string packagePath = Environment.GetEnvironmentVariable(variable: "NETAGENTS_PACKAGE_PATH")
                ?? await ConsumerBuild.PackAnalyzer(workspace.FullName);

            string instructions = await File.ReadAllTextAsync(Path.Combine(ConsumerBuild.FindRepository(), path2: "INSTALL.md"));

            string version = SecurityElement.Escape(PackageArtifact.VerifyPackageContents(packagePath));
            string[] blocks = instructions.Split(separator: "```");
            string packages = Path.Combine(workspace.FullName, path2: "packages");

            // One project takes its versions from Directory.Packages.props and the other keeps its own; both sit below
            // the same Directory.Build.props.
            string centralDirectory = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Central")).FullName;
            string pinnedDirectory = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Pinned")).FullName;
            string centralProject = Path.Combine(centralDirectory, path2: "Central.csproj");
            string pinnedProject = Path.Combine(pinnedDirectory, path2: "Pinned.csproj");

            string sourceConfiguration = $$"""
                <configuration><packageSources><clear />
                <add key="local" value="{{SecurityElement.Escape(Path.GetDirectoryName(Path.GetFullPath(packagePath)))}}" />
                </packageSources></configuration>
                """;

            string centralVersions = $"""
                <Project>
                  <PropertyGroup>
                    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
                  </PropertyGroup>
                {Snippet(blocks, element: "<GlobalPackageReference ", version)}
                </Project>
                """;

            string sharedProperties = $"""
                <Project>
                {Snippet(blocks, element: "<PackageReference ", version)}
                </Project>
                """;

            // A single framework in TargetFrameworks makes an outer build, which has no analyzers of its own.
            string centralContent = $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFrameworks>{{ConsumerBuild.Framework}}</TargetFrameworks>
                  </PropertyGroup>
                </Project>
                """;

            string pinnedContent = $$"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>{{ConsumerBuild.Framework}}</TargetFramework>
                    <ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>
                  </PropertyGroup>
                </Project>
                """;

            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "NuGet.Config"), sourceConfiguration);
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Directory.Packages.props"), centralVersions);
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Directory.Build.props"), sharedProperties);

            // Neither project names the package: each takes it only through the props files above it.
            await File.WriteAllTextAsync(centralProject, centralContent);
            await File.WriteAllTextAsync(pinnedProject, pinnedContent);

            // A versioned reference that reached the project with central versions too would fail its restore with
            // NU1008, beside NU1504 for the duplicate.
            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["restore", centralProject, "--packages", packages],
                forbiddenOutput: ["NU1008", "NU1504"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["restore", pinnedProject, "--packages", packages],
                forbiddenOutput: ["NU1008", "NU1504"]);

            string[] coverage = ["msbuild", "-t:ResolveLockFileAnalyzers", "-getProperty:AnalysisModeStyle", "-getItem:Analyzer"];

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: [.. coverage, centralProject, $"-p:TargetFramework={ConsumerBuild.Framework}"],
                expectedOutput: ["AllEnabledByDefault", "NetAgents.Analyzers.dll"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: [.. coverage, pinnedProject],
                expectedOutput: ["AllEnabledByDefault", "NetAgents.Analyzers.dll"]);
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    // The one XML block of INSTALL.md that holds the element, with the package version in place of VERSION.
    private static string Snippet(string[] blocks, string element, string version)
    {
        string block = Assert.Single(blocks,
            candidate => candidate.StartsWith(value: "xml", StringComparison.Ordinal) && candidate.Contains(element, StringComparison.Ordinal));

        return block["xml".Length..].Replace(oldValue: "VERSION", version, StringComparison.Ordinal);
    }
}
