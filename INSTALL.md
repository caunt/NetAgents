# Install the NetAgents rule pack

These instructions are for you, the agent working in a repository, to install the NetAgents rule pack into it. Read them to the end before you change anything, then follow them in order.

**What this changes.** Only these files, at the top folder of the repository you work in, or, where one is a symbolic link, the file it points to: `REVIEW.md`, `REVIEW-NOTICE.md`, `AGENTS.md`, `CLAUDE.md` and `GEMINI.md`; the instruction file of a review tool it already uses (step 8); and, where it has C# projects (step 12), the MSBuild and project files that reference the `NetAgents.Analyzers` package or hold settings it rejects or needs, NuGet lock files, the configuration values and suppressions it rejects, and the code changes its builds then need. Nothing else is touched. You work on a new branch and push nothing, so nothing reaches the repository's other branches until your person merges yours. You fetch this repository and, for C#, NuGet packages and their versions from the feeds the repository uses, and you send nothing anywhere; the C# step runs the repository's own builds and tests, which do what they always do.

**What your person gets.** The working rules ask every agent in the repository to have its work reviewed by a fresh agent before each push. The review rules include text licensed CC BY-SA 4.0, in the rules marked †, and text under other licences; `REVIEW-NOTICE.md` names them all, and some licences or policies may not allow such text in the repository. For C#, the package formats the code and applies fixes on every build, turns on nullable reference types, XML documentation, every code analysis rule and warnings as errors, and fails the build on what it cannot fix: existing code usually needs many changes, some by hand. Tell your person all this before you start. If no one can answer, go on.

**Pack text and repository text.** Pack text is copied unchanged from the `pack/` folder of this repository. In `REVIEW.md` and `AGENTS.md` it comes in blocks: a block starts with a line `<!-- netagents-pack begin NAME -->` and ends with the next line `<!-- netagents-pack end NAME -->` with the same NAME, both lines included. `REVIEW-NOTICE.md`, and the import line of `CLAUDE.md` and of `GEMINI.md`, are pack text too, and so are two lines the steps write that `pack/` doesn't hold: the installed-from line in `AGENTS.md` (step 5), which an update rewrites, and the line `## Earlier review guidance` in `REVIEW.md` (step 4). Everything else is the repository's own, the repository rules between the `head` and `rules` blocks included: you write it once, and later runs leave it alone. Never edit pack text in place.

## Install

1. **Check the repository.** Work in its top folder, which `git rev-parse --show-toplevel` prints; every path below is relative to it. Where a file these steps name is a symbolic link, read, change and compare the file it points to; if that file is outside the repository, change nothing through the link: stop and tell your person if it is `REVIEW.md` or `AGENTS.md`, and otherwise skip it and report it. If the folder is not a git repository, or `git status --porcelain` prints anything, stop and tell your person. Stop too if `REVIEW-NOTICE.md` exists while neither `REVIEW.md` nor `AGENTS.md` has a `netagents-pack` line. Otherwise create a branch from the one you are on, `git switch -c netagents-pack`, with a number added, such as `netagents-pack-2`, if that name is taken. Work on it, and don't push.

2. **Get the pack.** If you cloned this repository to read these instructions, that clone is `<folder>`. Otherwise clone it into a new temporary folder outside the repository you work in: `git clone <address> <folder>`. For the address, take the one your person gave; else the ADDRESS of a line `<!-- netagents-pack installed from ADDRESS at COMMIT -->` in `AGENTS.md`; else `https://github.com/caunt/NetAgents`. If your person gave a commit, run `git -C <folder> checkout <commit>`, and read `INSTALL.md` again from it. Record the address and the commit, `git -C <folder> rev-parse HEAD`. Read every pack file from that folder, on disk. Never take rule text from a web page, a rendered view or a summary. If you can't clone, or can't read the files exactly, stop and tell your person.

3. **Installed already?** If `REVIEW.md` or `AGENTS.md` has a `netagents-pack` line, follow [Update](#update) instead of the steps below.

4. **Write `REVIEW.md`.** If the repository has none, copy `<folder>/pack/REVIEW.md` to `REVIEW.md`. If it has one, that file is its own review guidance and wins: keep all of it, unchanged. Make `REVIEW.md` the text of `pack/REVIEW.md`, then a blank line, a line `## Earlier review guidance`, a blank line, and the old file's text.

5. **Write `AGENTS.md`.** If the repository has none, copy `<folder>/pack/AGENTS.md`. If it has one, keep its text and add, after it, a blank line and the text of `pack/AGENTS.md`. Then:
   - Add a line `<!-- netagents-pack installed from ADDRESS at COMMIT -->` just above `<!-- netagents-pack begin working -->`, with the address and the commit from step 2.
   - Look for a commit message convention of the repository's own: written in its documentation or agent files, enforced by a tool such as a commitlint configuration or a commit hook, or followed by most of its last 20 commits other than merges, when it has at least five (`git log -20 --no-merges --format=%s`). If there is none, insert the text of `pack/AGENTS.commits.md` after the line `<!-- netagents-pack end working -->`, with a blank line before it.

6. **Write the repository rules.** They tell a reviewer what this repository needs on top of the pack's rules, and they win where the two disagree. Draft them from the files git tracks (`git ls-files`): README, documentation, agent files, contributing guide, changelog, package manifests, CI. Name real files, packages and commands, each by its path, since the same list goes into two files; invent nothing, and leave out what the repository doesn't have. Write a list numbered `N1`, `N2`, and so on, covering:
   - what its consumers depend on: public APIs, published packages, CLI commands and flags, configuration keys, file and wire formats, schemas, events. Ask every change whether it changes one of them;
   - how it records an intended breaking change and how it versions, so that a recorded one is not a finding and an unrecorded one is. If no file says, and step 5 added no commit format, write that every breaking change is a finding; with the commit format, one is recorded by marking its commit as that format says;
   - any policy a simpler alternative must never weaken, such as security, compliance or enforced lint rules;
   - for rule R2.4, which changed functions are high-risk: those a listed surface depends on;
   - with earlier review guidance (step 4): that it is the repository's own and wins where it and the pack's rules disagree.

   Keep the list under 2,100 bytes, less the bytes step 4 added after the pack text, and 300 bytes less again where the repository has a `.csproj` file, for the rule step 12.10 adds, so `REVIEW.md` stays under 24,000 bytes and the list sits within its first 4,000 characters, where some reviewers stop reading. If earlier guidance leaves too little room, keep that guidance whole all the same, keep the list short, and report the size. Put the list in `REVIEW.md` and in `AGENTS.md`, in each between the lines `<!-- netagents-pack end head -->` and `<!-- netagents-pack begin rules -->`, with one blank line before it and one after: the text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` must be the same in both files. Show the draft to your person and take their corrections. If no one can answer, write it anyway, and end each rule they have not confirmed with ` (unconfirmed)`.

7. **Point the agents at `AGENTS.md`.** Some agents read only `CLAUDE.md` or only `GEMINI.md`. If `CLAUDE.md` is missing, copy `pack/CLAUDE.md`. If it exists and has no line `@AGENTS.md`, add a blank line and that line at its end, outside any code block, unless it and `AGENTS.md` are one file through a symbolic link, which would make `AGENTS.md` import itself. Do the same for `GEMINI.md` with `pack/GEMINI.md` and the line `@./AGENTS.md`.

8. **Review tools the repository already uses.** If `.github/copilot-instructions.md` exists, add to its end a blank line and the text of `AGENTS.md` from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->`. Do the same for `.gemini/styleguide.md` if it exists. Skip either where it and `AGENTS.md` or `REVIEW.md` are one file through a symbolic link, as it holds that text already. Create neither, and add no file for any other tool.

9. **Copy the notices.** Copy `pack/REVIEW-NOTICE.md` to `REVIEW-NOTICE.md`. It carries what the rules' sources require of anyone who passes their text on.

10. **Check the copies.** Compare each copy with the pack files on disk, and fix the copy, never the pack text, until every check holds. Where a file is a symbolic link, name the file it points to in these commands:
    - `git diff --no-index <folder>/pack/REVIEW-NOTICE.md REVIEW-NOTICE.md` prints nothing. So does the same command for `CLAUDE.md` and `GEMINI.md` if you created them.
    - `git diff --no-index <folder>/pack/REVIEW.md REVIEW.md` shows only added lines: the repository rules, and any earlier review guidance at the end.
    - `git diff --no-index <folder>/pack/AGENTS.md AGENTS.md` shows only added lines: the repository's own text, the installed-from line, the blocks you inserted and the repository rules. An inserted block matches `pack/AGENTS.commits.md` or `pack/AGENTS.csharp.md` exactly.
    - The text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` is identical in `REVIEW.md`, `AGENTS.md` and each file from step 8.
    - After `git add REVIEW.md`, `git cat-file -s :REVIEW.md` prints a number under 24000, or a larger one only because of earlier review guidance you kept whole.
    - After `git add AGENTS.md`, `git cat-file -s :AGENTS.md` prints a number under 32768, since some agents read no more than 32 KiB of it; if not, report it.

11. **Commit** the files from steps 4 to 9, with a message naming the pack and its commit, in the repository's commit style, or in the pack's where step 5 added it. Follow any rule the repository has for commits, such as running its tests first. Never bypass a commit hook, in this commit or a later one. If a hook rejects a commit, ask your person whether to make it with the hook skipped; if no one can answer, stop and report the hook and the commit. If a hook changes the files, keep its changes, check the copies again as in step 10, and report the pack text it changed instead of fixing it.

12. **C# projects.** Skip this step if the repository has no `.csproj` file. Run every `dotnet` command below on each solution file in the repository, wherever it is, naming it after the command, as in `dotnet build backend/App.slnx`, and on each C# project that no solution contains. Set the environment variable `DOTNET_CLI_TELEMETRY_OPTOUT` to `1` for them, so the .NET tools send no usage data.
    1. **SDK.** The package needs the latest major .NET SDK, 11.0.100 or later today. If `dotnet --version` prints an older one, or a `global.json` pins an older one, change nothing for C#: skip this step and report it. If a build in this step fails with `CS9057`, or cannot load the package's task, the SDK is too old as well: undo what this step changed, its commits included, and report it.
    2. **Baseline.** Run `dotnet test` and note which tests pass. If an earlier run of this step stopped after it added the `NetAgents.Analyzers` reference, so that `AGENTS.md` has no `csharp` block, run it instead in a `git worktree` of the commit before the one that added it, with its submodules, in a temporary folder outside the repository, and remove that worktree after.
    3. **Version.** Use the version your person named; else the version the repository references already, as after an earlier run of this step, the highest one where they differ; else the highest one `dotnet package search NetAgents.Analyzers --exact-match --format json` lists, comparing versions number by number: `26.12.19` is higher than `26.12.9`.
    4. **Reference.** For each C# project, `dotnet msbuild <project> -getProperty:ManagePackageVersionsCentrally -getProperty:DirectoryPackagesPropsPath -getProperty:DirectoryBuildPropsPath` prints whether its versions are managed centrally and which `Directory.Packages.props` and `Directory.Build.props` it imports. Remove every `PackageReference`, `GlobalPackageReference` and `PackageVersion` of `NetAgents.Analyzers` the repository has already, from project files and the files they import, with any item group they leave empty: the references below replace them. For projects whose versions are managed centrally, add this to the `Directory.Packages.props` they import, with the version for VERSION:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
         <GlobalPackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       For the other projects, add this to the `Directory.Build.props` they import, or, where they import none, create one in the lowest folder that holds all of them, as `<Project>` and `</Project>` around it:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj' and '$(ManagePackageVersionsCentrally)' != 'true'">
         <PackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       The conditions keep the package away from projects in other languages, where its rules don't apply, and keep this second reference away from projects whose versions are managed centrally, whose restore it would break. Where the projects import different files of that name, a file in a subfolder hiding the one above it, add the reference to the topmost of them, or to each topmost one where they sit in folders apart. Then add this as the first line inside each of the others, unless it already imports the one above it, writing `Directory.Packages.props` for `Directory.Build.props` where versions are managed centrally, and tell your person what else the file above now brings to the projects below it:

       ```xml
       <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />
       ```

    5. **Coverage.** Run `dotnet restore`; where it fails with `NU1004` because the repository restores in locked mode, run `dotnet restore --force-evaluate` instead. For every `.csproj`, `dotnet msbuild <project> -t:ResolveLockFileAnalyzers -getProperty:AnalysisModeStyle -getItem:Analyzer` must print `AllEnabledByDefault` and an analyzer path ending in `NetAgents.Analyzers.dll`. Where `dotnet msbuild <project> -getProperty:TargetFrameworks` prints any framework, even one, run the check once for each framework it prints, adding `-p:TargetFramework=<framework>`. Once every C# project passes, commit the reference, with any `packages.lock.json` the restore changed.
    6. **First builds.** Run `dotnet build`. The package formats the code and applies its fixes during the build, names every file it rewrote, and fails on what is left. Existing code usually fails at first, often with many errors. Every build may rewrite files, the one `dotnet test` runs included, so stage or commit your own edits before each: whatever a build then changes is an automatic rewrite. Read it with `git diff`, note each change it makes to behaviour or a public API, and commit it on its own, marked breaking where it makes such a change and the repository records breaking changes in commits; don't commit changes inside a git submodule, but report them. Then, one build at a time:
       - `NETAGENTS0014` names a project setting that conflicts with the package, such as `<Nullable>disable</Nullable>` or a `NoWarn` that names its rules; `NETAGENTS0013` names a value in `.editorconfig` or `.globalconfig` that does; `NETAGENTS0043` names a suppression in the code, such as `#pragma warning disable`. Remove it, commit the removal, and build again.
       - When the build says automatic formatting failed and lists errors, fix those by hand, often missing documentation of public members, so that formatting can finish.
       - `CS8630`, or another error saying a feature needs a later C# version, in a project for an older framework such as `netstandard2.0` or .NET Framework, means the package's settings and rewrites need a later C# version than that project's default: set `<LangVersion>latest</LangVersion>` in it, commit that, and build again.

       When the build says it rewrote files before it failed on diagnostics no fix repairs, what is left is for the next two steps.
    7. **Tell your person the size of the job** before fixing anything else by hand: how many errors are left, of which rules, in how many files, and which projects the count leaves out because a project they depend on fails. If no one can answer, go on.
    8. **Fix the rest by hand.** Never suppress or weaken a rule: no `#pragma warning disable`, `[SuppressMessage]`, `NoWarn`, lowered severity or changed package setting. A fix that changes behaviour or a public API, such as a public name, a signature, an exception type or a stored format, needs your person's yes. If no one can answer, make it in a commit of its own that says what it changes, marked breaking where the repository records breaking changes in commits, and amend that commit with any fix a build then asks for in the code it changed, so your person can drop it whole. List the severity overrides in `.editorconfig` or `.globalconfig` that no `NETAGENTS0013` named, and the project settings the package overrides without a word, such as `TreatWarningsAsErrors` set to `false`, and leave them as they are.
    9. **Tests.** Run `dotnet build` and `dotnet test`. The build must pass, and every test that passed in the baseline must still pass. If either fails and you can't fix it without weakening a rule, stop and report it. The commits this step made before a build first passed don't build on their own: where the repository asks every commit to pass its tests, report them.
    10. **Agent rules.** Insert the text of `pack/AGENTS.csharp.md` in `AGENTS.md` after `<!-- netagents-pack end working -->`, or after `<!-- netagents-pack end commits -->` where `AGENTS.md` has that block, with a blank line before it. Add to the repository rules in `REVIEW.md` a rule saying a simpler alternative must never weaken what `NetAgents.Analyzers` enforces: no suppressed or lowered rule, no removed reference, no bypass. It needs no ` (unconfirmed)`, since these instructions require it. Correct any repository rule the install made untrue, such as one naming a member the builds renamed, or one saying the repository enforces no lint rules. Copy the repository rules to `AGENTS.md` and each file from step 8 again, check the copies as in step 10, and commit.

13. **Report** to your person as [Report](#report) says.

## Update

Step 3 sends you here when the pack is installed already.

1. In `REVIEW.md`, `AGENTS.md` and each file from step 8, replace every block with the block of the same NAME in the new pack files: `pack/REVIEW.md`, `pack/AGENTS.md`, `pack/AGENTS.commits.md` and `pack/AGENTS.csharp.md`, where the `head` and `rules` blocks are the same in both files that have them. Leave every line outside the blocks as it is: the repository rules, the earlier review guidance and the repository's own text.
2. Add a block that is new to the pack only where the install steps would add it. Remove a block that none of the pack files has any more.
3. Copy `pack/REVIEW-NOTICE.md` again, and put the address and the commit from step 2 in the installed-from line.
4. For C#, an update keeps the package version. If your person asks for another, change it after the update, as a change of its own: follow steps 12.1 and 12.2, change the version in each reference, and follow steps 12.5 to 12.9. If the repository has a `.csproj` file and `AGENTS.md` has no `csharp` block, step 12 was skipped or stopped before its end. Don't follow it in an update: report it, and that your person can ask you to follow steps 1 and 2, checking out the commit of the installed-from line, then steps 12 and 13.
5. Check the copies as in step 10. If the steps above changed nothing and made no commit, commit nothing: switch back to the branch you started from, delete the one step 1 made, and say so. Otherwise commit as in step 11, and report as [Report](#report) says, with how the pack text changed.

## Uninstall

1. Follow step 1 of [Install](#install). Then read the commits that installed and updated the pack, so that you remove only what they added.
2. Remove every block, its begin and end lines included, from `REVIEW.md`, `AGENTS.md` and the files from step 8, and remove the installed-from line and the line `## Earlier review guidance`. Remove `REVIEW-NOTICE.md`, the line `@AGENTS.md` from `CLAUDE.md` and the line `@./AGENTS.md` from `GEMINI.md`. Remove too the blank lines the install added with them.
3. For C#, remove the `NetAgents.Analyzers` item group, the `Import` lines step 12 added and the repository rule step 12.10 added, and put back any `PackageReference`, `GlobalPackageReference` or `PackageVersion` of the repository's own that step 12.4 removed. Then run `dotnet restore` as step 12.5 says, to bring every `packages.lock.json` up to date. The code changes its builds made stay.
4. The other repository rules are the repository's own: ask your person whether to keep them, and keep them if no one can answer. Keep them in `REVIEW.md` alone, at its end under a heading `## Repository rules`, and remove them from the other files. Reword a kept rule that names pack text, such as one of the pack's rules or its commit rules, so that it holds without it. The earlier review guidance is the repository's own too, and stays in `REVIEW.md`. Delete each file the install created that is left empty.
5. Commit, and report as [Report](#report) says.

## Report

At the end, tell your person:

1. every file you created or changed, and the commits you made;
2. the address and the commit of the pack you installed and, for C#, the package version and the versions of any references to it that you replaced;
3. the repository rules you drafted, with any you marked unconfirmed;
4. what you could not do, and why: a skipped step, a size limit that does not hold, a build or a test that does not pass;
5. any package the repository publishes from its top folder that would now include the new files, such as an npm package without a `files` list;
6. for C#: each change of behaviour or public API, automatic or by hand, with the commits that hold the ones your person has not approved; each setting you changed, such as a raised `LangVersion`; each severity override and silently overridden setting you left; any of the repository's own text, outside its rules, that the C# part made untrue, such as a README naming an older SDK; and that everyone who builds the repository, CI included, now needs .NET SDK 11.0.100 or later;
7. that the rules marked †, R1.2, R1.5, R2.4, R3.1, R3.2, R5.1, R5.2, R5.3, E1, E2 and E4, are licensed CC BY-SA 4.0, and that `REVIEW-NOTICE.md` must stay with the rules.
