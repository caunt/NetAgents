using System.Security;
using System.Text.Json;

namespace NetAgents.Analyzers.Tests.Packaging;

/// <summary>
/// Verifies the package references and the <c>Import</c> line that <c>INSTALL.md</c> tells an agent to add, its check of
/// them, and its listings of a project's packages and compiled files, all taken from its text.
/// </summary>
public sealed class InstallReferenceTests
{
    /// <summary>
    /// Verifies that the <c>Directory.Build.props</c> step 12.4 creates in the top folder of a repository whose project
    /// imported one from the folder above keeps that file's settings where it exists, and still restores and passes the
    /// coverage check of step 12.5 where it doesn't, as in a clone elsewhere.
    /// </summary>
    [Fact]
    public async Task ImportsTheBuildPropertiesAboveOnlyWhereTheyExist()
    {
        await VerifyImportAbove(fileName: "Directory.Build.props", element: "<PackageReference ", string.Empty);
    }

    /// <summary>
    /// Verifies the same for the <c>Directory.Packages.props</c> of a project whose versions are managed centrally, with
    /// the <c>Import</c> line written for that name in both places.
    /// </summary>
    [Fact]
    public async Task ImportsTheCentralVersionsAboveOnlyWhereTheyExist()
    {
        await VerifyImportAbove(fileName: "Directory.Packages.props",
            element: "<GlobalPackageReference ",
            properties: "<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>");
    }

    /// <summary>
    /// Verifies that step 12.2's listing of a project's <c>Compile</c> items names one that a build target adds from
    /// outside the project's folder, which evaluating the project alone doesn't show, run once for each framework as step
    /// 12.5 runs its check, in a project that targets two and references a project that targets one of them; and that
    /// only the listing given a solution's folder names one that a target adds only in a solution build.
    /// </summary>
    [Fact]
    public async Task ListsCompileItemsTargetsAdd()
    {
        DirectoryInfo workspace = Directory.CreateTempSubdirectory(prefix: "netagents-install-compile-");

        try
        {
            string instructions = await File.ReadAllTextAsync(Path.Combine(ConsumerBuild.FindRepository(), path2: "INSTALL.md"));

            string[] spans = instructions.Split(separator: '`');
            string framework = Span(spans, start: "-p:TargetFramework=");
            string solution = Span(spans, start: "-p:SolutionDir=");
            string windows = $"{ConsumerBuild.Framework}-windows";

            // Found by what it lists rather than by the tool it starts with, so that a listing run with another tool fails
            // on what it does.
            string[] listing = Assert.Single(spans, static candidate => candidate.Contains(value: "<project> -getItem:Compile", StringComparison.Ordinal))
                .Split(separator: ' ')[1..];

            string directory = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Probe")).FullName;
            string project = Path.Combine(directory, path2: "Probe.csproj");
            string libraryProperties = $"<TargetFramework>{ConsumerBuild.Framework}</TargetFramework>";

            string library = await WriteProject(workspace.FullName, fileName: "Library.csproj", libraryProperties);

            // The project's own folder holds nothing to compile: a target adds a file from the folder above. Both of its
            // frameworks use the targeting pack the SDK carries, so nothing needs a package feed. Without Windows Forms or
            // WPF, a Windows framework builds anywhere without EnableWindowsTargeting, which off Windows would download
            // the Windows Desktop targeting pack for every framework from a feed the workspace clears.
            string content = $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFrameworks>{ConsumerBuild.Framework};{windows}</TargetFrameworks>
                  </PropertyGroup>
                  <ItemGroup>
                    <ProjectReference Include="{SecurityElement.Escape(library)}" />
                  </ItemGroup>
                  <Target Name="AddOutside" BeforeTargets="CoreCompile">
                    <ItemGroup>
                      <Compile Include="../Outside.cs" />
                    </ItemGroup>
                  </Target>
                  <Target Name="AddShared" BeforeTargets="CoreCompile" Condition="'$(SolutionDir)' != '*Undefined*'">
                    <ItemGroup>
                      <Compile Include="$(SolutionDir)Shared.cs" />
                    </ItemGroup>
                  </Target>
                </Project>
                """;

            string outside = """
                namespace Probe;

                internal static class Outside
                {
                }
                """;

            string shared = """
                namespace Probe;

                internal static class Shared
                {
                }
                """;

            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "NuGet.Config"),
                contents: "<configuration><packageSources><clear /></packageSources></configuration>");

            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Outside.cs"), outside);
            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "Shared.cs"), shared);
            await File.WriteAllTextAsync(project, content);

            // Only a build runs the target, so only a listing that builds names the file. A restore given one framework
            // restores the referenced project for that framework alone, and its build for its own then fails with
            // NETSDK1005.
            string[] frameworks = [ConsumerBuild.Framework, windows];

            // Each listing restores into a packages folder of the workspace's own, so that a package the machine's cache
            // holds can't let the probe restore here what a runner's empty cache can't.
            string packages = $"-p:RestorePackagesPath={Path.Combine(workspace.FullName, path2: "packages")}/";

            foreach (string target in frameworks)
            {
                string[] arguments = [.. Check(listing, project), framework.Replace(oldValue: "<framework>", target, StringComparison.Ordinal), packages];

                await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                    arguments,
                    expectedOutput: ["Outside.cs"],
                    forbiddenOutput: ["Shared.cs"]);
            }

            // A build of the project on its own leaves SolutionDir undefined, so only the listing given the folder of a
            // solution, as a solution build gives it, names the file a target adds from there.
            string single = framework.Replace(oldValue: "<framework>", ConsumerBuild.Framework, StringComparison.Ordinal);
            string folder = solution.Replace(oldValue: "<solution folder>", workspace.FullName, StringComparison.Ordinal);
            string[] solutionArguments = [.. Check(listing, project), single, folder, packages];

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                solutionArguments,
                expectedOutput: ["Outside.cs", "Shared.cs"]);
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Verifies a C# project whose versions are managed centrally and one that opts out of them, both under one
    /// <c>Directory.Build.props</c>, each restore the package once and pass the coverage check of step 12.5, run once for
    /// each framework where <c>TargetFrameworks</c> names a single one, while a Visual Basic project of either kind gets no
    /// reference; and that step 12.2's package listing shows a reference to the package, with the version it takes, in
    /// both C# projects, none in one below props files of its own, as a submodule may have, and a version alone, with no
    /// reference, in one kept out of central versions below a file that holds only that version; and that only the listing
    /// given a solution's folder shows the reference a solution build gives a project that imports the shared file from it.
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

            // The command step 12.2 and step 12.4 run on a project to see whether the package reaches it.
            string[] reach = Span(spans, start: "dotnet msbuild <project> -getItem:PackageReference").Split(separator: ' ')[1..];

            // The argument step 12.2 adds to a project's listings for each solution that builds it.
            string folder = Span(spans, start: "-p:SolutionDir=").Replace(oldValue: "<solution folder>",
                workspace.FullName,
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

            // A folder with props files of its own, as a submodule may have, keeps the files above from its project.
            string isolated = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Submodule")).FullName;

            await File.WriteAllTextAsync(Path.Combine(isolated, path2: "Directory.Build.props"), contents: "<Project />");
            await File.WriteAllTextAsync(Path.Combine(isolated, path2: "Directory.Packages.props"), contents: "<Project />");

            string isolatedProject = await WriteProject(isolated, fileName: "Isolated.csproj", listed);

            // A folder whose central file holds only a version of the package, for a project kept out of central versions,
            // as a third-party submodule below a repository's central file may be.
            string vendor = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Vendor")).FullName;
            string vendorVersions = $"""<Project><ItemGroup><PackageVersion Include="NetAgents.Analyzers" Version="{version}" /></ItemGroup></Project>""";

            await File.WriteAllTextAsync(Path.Combine(vendor, path2: "Directory.Build.props"), contents: "<Project />");
            await File.WriteAllTextAsync(Path.Combine(vendor, path2: "Directory.Packages.props"), vendorVersions);

            string optedOutProject = await WriteProject(vendor, fileName: "OptedOut.csproj", pinned);

            // A folder with props files of its own whose project imports the shared one only where a solution build gives it
            // the solution's folder, as an older project outside the repository that a solution lists may.
            string elsewhere = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "Elsewhere")).FullName;
            string solutionOnlyProject = Path.Combine(elsewhere, path2: "SolutionOnly.csproj");

            string solutionOnlyContent = $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <TargetFramework>{ConsumerBuild.Framework}</TargetFramework>
                  </PropertyGroup>
                  <Import Project="$(SolutionDir)Directory.Build.props" Condition="Exists('$(SolutionDir)Directory.Build.props')" />
                </Project>
                """;

            await File.WriteAllTextAsync(Path.Combine(elsewhere, path2: "Directory.Build.props"), contents: "<Project />");
            await File.WriteAllTextAsync(Path.Combine(elsewhere, path2: "Directory.Packages.props"), contents: "<Project />");
            await File.WriteAllTextAsync(solutionOnlyProject, solutionOnlyContent);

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
                Check(reach, centralBasicProject),
                forbiddenOutput: ["NetAgents.Analyzers"]);

            await ConsumerBuild.RunDevelopmentKit(workspace.FullName,
                Check(reach, pinnedBasicProject),
                forbiddenOutput: ["NetAgents.Analyzers"]);

            // Step 12.2's package listing shows the reference the package reaches a project by, apart from a version alone.
            JsonElement centralItems = await ListPackages(workspace.FullName, reach, centralProject);
            JsonElement pinnedItems = await ListPackages(workspace.FullName, reach, pinnedProject);
            JsonElement isolatedItems = await ListPackages(workspace.FullName, reach, isolatedProject);
            JsonElement optedOutItems = await ListPackages(workspace.FullName, reach, optedOutProject);

            // Where versions are managed centrally, the reference holds none, and a PackageVersion item carries it.
            Assert.Equal(string.Empty, Assert.Single(Versions(centralItems, type: "PackageReference")));
            Assert.Equal(version, Assert.Single(Versions(centralItems, type: "PackageVersion")));
            Assert.Equal(version, Assert.Single(Versions(pinnedItems, type: "PackageReference")));

            // Props files of a folder's own keep the package out, and a version alone is no reference.
            Assert.Empty(Versions(isolatedItems, type: "PackageReference"));
            Assert.Empty(Versions(isolatedItems, type: "PackageVersion"));
            Assert.Empty(Versions(optedOutItems, type: "PackageReference"));
            Assert.Equal(version, Assert.Single(Versions(optedOutItems, type: "PackageVersion")));

            // Only the listing given the solution's folder, as a build of that solution sets it, shows the reference that
            // build gives the project.
            JsonElement aloneItems = await ListPackages(workspace.FullName, reach, solutionOnlyProject);
            JsonElement solutionItems = await ListPackages(workspace.FullName, reach: [.. reach, folder], solutionOnlyProject);

            Assert.Empty(Versions(aloneItems, type: "PackageReference"));
            Assert.Equal(version, Assert.Single(Versions(solutionItems, type: "PackageReference")));
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    // One of INSTALL.md's commands for one project, with its path in place of <project>.
    private static string[] Check(string[] check, string project)
    {
        return Array.ConvertAll(check, argument => argument == "<project>" ? project : argument);
    }

    // Step 12.2's package listing for one project, written to a file and read back: the items it lists.
    private static async Task<JsonElement> ListPackages(string workspacePath, string[] reach, string project)
    {
        string file = Path.Combine(workspacePath, Path.GetRandomFileName());

        await ConsumerBuild.RunDevelopmentKit(workspacePath, arguments: [.. Check(reach, project), $"-getResultOutputFile:{file}"])
            .ConfigureAwait(continueOnCapturedContext: false);

        string output = await File.ReadAllTextAsync(file).ConfigureAwait(continueOnCapturedContext: false);

        using JsonDocument document = JsonDocument.Parse(output);

        return document.RootElement.GetProperty(propertyName: "Items").Clone();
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

    // Step 12.4's file in the top folder of a repository whose project imported one of that name from the folder above,
    // restored, checked and evaluated first with that file and then, as in a clone elsewhere, without it.
    private static async Task VerifyImportAbove(string fileName, string element, string properties)
    {
        DirectoryInfo workspace = Directory.CreateTempSubdirectory(prefix: "netagents-install-import-");

        try
        {
            string packagePath = Environment.GetEnvironmentVariable(variable: "NETAGENTS_PACKAGE_PATH")
                ?? await ConsumerBuild.PackAnalyzer(workspace.FullName).ConfigureAwait(continueOnCapturedContext: false);

            string instructions = await File.ReadAllTextAsync(Path.Combine(ConsumerBuild.FindRepository(), path2: "INSTALL.md"))
                .ConfigureAwait(continueOnCapturedContext: false);

            string version = SecurityElement.Escape(PackageArtifact.VerifyPackageContents(packagePath));
            string[] blocks = instructions.Split(separator: "```");
            string[] spans = instructions.Split(separator: '`');
            string[] check = Span(spans, start: "dotnet msbuild <project> -t:").Split(separator: ' ')[1..];

            // Packages restore into the workspace, and the folder above the repository holds a file of that name, as a
            // folder of a person's repositories may.
            string packages = Path.Combine(workspace.FullName, path2: "packages");
            string above = Directory.CreateDirectory(Path.Combine(workspace.FullName, path2: "above")).FullName;
            string repository = Directory.CreateDirectory(Path.Combine(above, path2: "repository")).FullName;
            string sharedFile = Path.Combine(above, fileName);

            // Step 12.4's file starts with the Import line, written for its own name in both places, then the reference.
            string importLine = Snippet(blocks, element: "<Import ", version).Replace(oldValue: "Directory.Build.props",
                fileName,
                StringComparison.Ordinal);

            string sourceConfiguration = $$"""
                <configuration><packageSources><clear />
                <add key="local" value="{{SecurityElement.Escape(Path.GetDirectoryName(Path.GetFullPath(packagePath)))}}" />
                </packageSources></configuration>
                """;

            string sharedContent = """
                <Project>
                  <PropertyGroup>
                    <Company>Settings above the repository</Company>
                  </PropertyGroup>
                </Project>
                """;

            string repositoryContent = $"""
                <Project>
                {importLine}
                {Snippet(blocks, element, version)}
                </Project>
                """;

            await File.WriteAllTextAsync(Path.Combine(workspace.FullName, path2: "NuGet.Config"), sourceConfiguration)
                .ConfigureAwait(continueOnCapturedContext: false);

            await File.WriteAllTextAsync(sharedFile, sharedContent).ConfigureAwait(continueOnCapturedContext: false);

            await File.WriteAllTextAsync(Path.Combine(repository, fileName), repositoryContent)
                .ConfigureAwait(continueOnCapturedContext: false);

            string projectProperties = $"<TargetFramework>{ConsumerBuild.Framework}</TargetFramework>{properties}";

            string project = await WriteProject(repository, fileName: "App.csproj", projectProperties).ConfigureAwait(continueOnCapturedContext: false);

            // With the file above, its setting reaches the project.
            await VerifyProject(repository, project, packages, check, company: "Settings above the repository")
                .ConfigureAwait(continueOnCapturedContext: false);

            // Without it, the import is skipped instead of failing with MSB4020, and its setting is gone.
            File.Delete(sharedFile);

            await VerifyProject(repository, project, packages, check, company: null)
                .ConfigureAwait(continueOnCapturedContext: false);
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }

    // Restores the project, then runs step 12.5's check on it and reads its Company, both without the MSB4020 an import
    // of a missing file raises when the project is evaluated, which restore alone lets pass: the Company is the value of
    // the file above where one is given, and anything else where none is.
    private static async Task VerifyProject(string repository, string project, string packages, string[] check, string? company)
    {
        string[] coverage = ["AllEnabledByDefault", "NetAgents.Analyzers.dll"];
        string[] expected = company is null ? [] : [company];
        string[] forbidden = company is null ? ["MSB4020", "Settings above the repository"] : ["MSB4020"];

        await ConsumerBuild.RunDevelopmentKit(repository, arguments: ["restore", project, "--packages", packages])
            .ConfigureAwait(continueOnCapturedContext: false);

        await ConsumerBuild.RunDevelopmentKit(repository, Check(check, project), expectedOutput: coverage, forbiddenOutput: ["MSB4020"])
            .ConfigureAwait(continueOnCapturedContext: false);

        await ConsumerBuild.RunDevelopmentKit(repository, arguments: ["msbuild", project, "-getProperty:Company"], expectedOutput: expected, forbiddenOutput: forbidden)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    // The version each item of the package of one type holds in a listing, empty where it holds none.
    private static string[] Versions(JsonElement items, string type)
    {
        List<string> versions = [];

        foreach (JsonElement item in items.GetProperty(type).EnumerateArray())
        {
            if (item.GetProperty(propertyName: "Identity").GetString() == "NetAgents.Analyzers")
                versions.Add(item.TryGetProperty(propertyName: "Version", out JsonElement value) ? value.GetString() ?? string.Empty : string.Empty);
        }

        return [.. versions];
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
