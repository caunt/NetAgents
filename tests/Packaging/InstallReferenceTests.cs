using System.Security;

namespace NetAgents.Analyzers.Tests.Packaging;

/// <summary>
/// Verifies the package references that <c>INSTALL.md</c> tells an agent to add, and its check of them, taken from its
/// text.
/// </summary>
public sealed class InstallReferenceTests
{
    /// <summary>
    /// Verifies a C# project whose versions are managed centrally and one that opts out of them, both under one
    /// <c>Directory.Build.props</c>, each restore the package once and pass the coverage check of step 12.5, run once for
    /// each framework where <c>TargetFrameworks</c> names a single one, while a Visual Basic project of either kind gets no
    /// reference.
    /// </summary>
    [Fact]
    public async Task ReachesCSharpProjectsWithAndWithoutCentralVersions()
    {
        DirectoryInfo workspace = Directory.CreateTempSubdirectory(prefix: "netagents-install-references-");

        try
        {
            string packagePath = Environment.GetEnvironmentVariable(variable: "NETAGENTS_PACKAGE_PATH")
                ?? await ConsumerBuild.PackAnalyzer(workspace.FullName);

            string instructions = await File.ReadAllTextAsync(Path.Combine(ConsumerBuild.FindRepository(), path2: "INSTALL.md"));

            string version = SecurityElement.Escape(PackageArtifact.VerifyPackageContents(packagePath));
            string[] blocks = instructions.Split(separator: "```");
            string[] spans = instructions.Split(separator: '`');
            string packages = Path.Combine(workspace.FullName, path2: "packages");

            // Step 12.5's check, and the argument it adds once for each framework a TargetFrameworks list names.
            string[] check = Span(spans, start: "dotnet msbuild <project> -t:").Split(separator: ' ')[1..];

            string framework = Span(spans, start: "-p:TargetFramework=").Replace(oldValue: "<framework>",
                ConsumerBuild.Framework,
                StringComparison.Ordinal);

            // In each language, one project takes its versions from Directory.Packages.props and one keeps its own. A
            // single framework in TargetFrameworks makes an outer build, which has no analyzers of its own.
            string listed = $"<TargetFrameworks>{ConsumerBuild.Framework}</TargetFrameworks>";
            string pinned = $"<TargetFramework>{ConsumerBuild.Framework}</TargetFramework><ManagePackageVersionsCentrally>false</ManagePackageVersionsCentrally>";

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

            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "NuGet.Config"), sourceConfiguration);
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Directory.Packages.props"), centralVersions);
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Directory.Build.props"), sharedProperties);

            // None of the projects names the package: each takes it, or not, only through the props files above it.
            string centralProject = await WriteProject(workspace.FullName, fileName: "Central.csproj", listed);
            string pinnedProject = await WriteProject(workspace.FullName, fileName: "Pinned.csproj", pinned);
            string centralBasicProject = await WriteProject(workspace.FullName, fileName: "CentralBasic.vbproj", listed);
            string pinnedBasicProject = await WriteProject(workspace.FullName, fileName: "PinnedBasic.vbproj", pinned);

            // A versioned reference that reached the project with central versions too would fail its restore with
            // NU1008, beside NU1504 for the duplicate.
            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["restore", centralProject, "--packages", packages],
                forbiddenOutput: ["NU1008", "NU1504"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["restore", pinnedProject, "--packages", packages],
                forbiddenOutput: ["NU1008", "NU1504"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: [.. Check(check, centralProject), framework],
                expectedOutput: ["AllEnabledByDefault", "NetAgents.Analyzers.dll"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: Check(check, pinnedProject),
                expectedOutput: ["AllEnabledByDefault", "NetAgents.Analyzers.dll"]);

            // The package's rules are for C# only, so neither file gives it to a project in another language.
            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["msbuild", centralBasicProject, "-getItem:PackageReference"],
                forbiddenOutput: ["NetAgents.Analyzers"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                arguments: ["msbuild", pinnedBasicProject, "-getItem:PackageReference"],
                forbiddenOutput: ["NetAgents.Analyzers"]);
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    // Step 12.5's check for one project, with its path in place of <project>.
    private static string[] Check(string[] check, string project)
    {
        return Array.ConvertAll(check, argument => argument == "<project>" ? project : argument);
    }

    // The one XML block of INSTALL.md that holds the element, with the package version in place of VERSION.
    private static string Snippet(string[] blocks, string element, string version)
    {
        string block = Assert.Single(blocks,
            candidate => candidate.StartsWith(value: "xml", StringComparison.Ordinal) && candidate.Contains(element, StringComparison.Ordinal));

        return block["xml".Length..].Replace(oldValue: "VERSION", version, StringComparison.Ordinal);
    }

    // The one code span of INSTALL.md that starts with the text given.
    private static string Span(string[] spans, string start)
    {
        return Assert.Single(spans, candidate => candidate.StartsWith(start, StringComparison.Ordinal));
    }

    // A project in a folder of its own, named after it, with the properties given and nothing else.
    private static async Task<string> WriteProject(string workspacePath, string fileName, string properties)
    {
        string name = Path.GetFileNameWithoutExtension(fileName);
        string directory = Directory.CreateDirectory(Path.Combine(workspacePath, name)).FullName;
        string project = Path.Combine(directory, fileName);

        string content = $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                {properties}
              </PropertyGroup>
            </Project>
            """;

        await File.WriteAllTextAsync(project, content).ConfigureAwait(continueOnCapturedContext: false);

        return project;
    }
}
