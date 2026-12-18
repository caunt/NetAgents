# Install the NetAgents rule pack

These instructions are for you, the agent working in a repository, to install the NetAgents rule pack into it. Read them to the end before you change anything, then follow them in order.

**What this changes.** Only these files, at the top folder of the repository you work in: `REVIEW.md`, `REVIEW-NOTICE.md`, `AGENTS.md`, `CLAUDE.md` and `GEMINI.md`; the instruction file of a review tool it already uses (step 8); and, where it has C# projects, the MSBuild files that reference the `NetAgents.Analyzers` package, NuGet lock files, and the code changes its builds then need (step 12). Nothing else is touched. You work on a new branch and push nothing, so nothing reaches the repository's other branches until your person merges yours. Apart from fetching this repository and, for C#, NuGet packages and their versions from the feeds the repository uses, nothing is sent anywhere.

**What your person gets.** The working rules ask every agent in the repository to have its work reviewed by a fresh agent before each push. The review rules include text licensed CC BY-SA 4.0, in the rules marked †, and text under other licences; `REVIEW-NOTICE.md` names them all, and some licences or policies may not allow such text in the repository. For C#, the package formats the code and applies fixes on every build, turns on nullable reference types, XML documentation, every code analysis rule and warnings as errors, and fails the build on what it cannot fix: existing code usually needs many changes, some by hand. Tell your person all this before you start. If no one can answer, go on.

**Pack text and repository text.** Pack text is copied unchanged from the `pack/` folder of this repository. In `REVIEW.md` and `AGENTS.md` it comes in blocks: a block starts with a line `<!-- netagents-pack begin NAME -->` and ends with the next line `<!-- netagents-pack end NAME -->` with the same NAME, both lines included. `REVIEW-NOTICE.md`, and the import line of `CLAUDE.md` and of `GEMINI.md`, are pack text too. Everything else is the repository's own, the repository rules between the `head` and `rules` blocks included: you write it once, and later runs leave it alone. Never edit pack text in place.

## Install

1. **Check the repository.** Work in its top folder, which `git rev-parse --show-toplevel` prints; every path below is relative to it. If the folder is not a git repository, or `git status --porcelain` prints anything, stop and tell your person. Stop too if `REVIEW-NOTICE.md` exists while neither `REVIEW.md` nor `AGENTS.md` has a `netagents-pack` line. Otherwise create a branch from the one you are on, `git switch -c netagents-pack`, with a number added, such as `netagents-pack-2`, if that name is taken. Work on it, and don't push.

2. **Get the pack.** Clone it into a new temporary folder outside the repository you work in: `git clone <address> <folder>`. For the address, take the one your person gave; else the ADDRESS of a line `<!-- netagents-pack installed from ADDRESS at COMMIT -->` in `AGENTS.md`; else `https://github.com/caunt/NetAgents`. If your person gave a commit, run `git -C <folder> checkout <commit>`. Record the address and the commit, `git -C <folder> rev-parse HEAD`. Read every pack file from that folder, on disk. Never take rule text from a web page, a rendered view or a summary. If you can't clone, or can't read the files exactly, stop and tell your person.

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

   Keep the list under 2,100 bytes, less the bytes step 4 added after the pack text, so `REVIEW.md` stays under 24,000 bytes and the list sits within its first 4,000 characters, where some reviewers stop reading. If earlier guidance leaves too little room, keep that guidance whole all the same, keep the list short, and report the size. Put the list in `REVIEW.md` and in `AGENTS.md`, in each between the lines `<!-- netagents-pack end head -->` and `<!-- netagents-pack begin rules -->`, with one blank line before it and one after: the text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` must be the same in both files. Show the draft to your person and take their corrections. If no one can answer, write it anyway, and end each rule they have not confirmed with ` (unconfirmed)`.

7. **Point the agents at `AGENTS.md`.** Some agents read only `CLAUDE.md` or only `GEMINI.md`. If `CLAUDE.md` is missing, copy `pack/CLAUDE.md`. If it exists, is not a link to `AGENTS.md` and has no line `@AGENTS.md`, add that line at its end, on a line of its own and outside any code block. Do the same for `GEMINI.md` with `pack/GEMINI.md` and the line `@./AGENTS.md`.

8. **Review tools the repository already uses.** If `.github/copilot-instructions.md` exists, add to its end a blank line and the text of `AGENTS.md` from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->`. Do the same for `.gemini/styleguide.md` if it exists. Create neither, and add no file for any other tool.

9. **Copy the notices.** Copy `pack/REVIEW-NOTICE.md` to `REVIEW-NOTICE.md`. It carries what the rules' sources require of anyone who passes their text on.

10. **Check the copies.** Compare each copy with the pack files on disk, and fix the copy, never the pack text, until every check holds:
    - `git diff --no-index <folder>/pack/REVIEW-NOTICE.md REVIEW-NOTICE.md` prints nothing. So does the same command for `CLAUDE.md` and `GEMINI.md` if you created them.
    - `git diff --no-index <folder>/pack/REVIEW.md REVIEW.md` shows only added lines: the repository rules, and any earlier review guidance at the end.
    - `git diff --no-index <folder>/pack/AGENTS.md AGENTS.md` shows only added lines: the repository's own text, the installed-from line, the blocks you inserted and the repository rules. An inserted block matches `pack/AGENTS.commits.md` or `pack/AGENTS.csharp.md` exactly.
    - The text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` is identical in `REVIEW.md`, `AGENTS.md` and each file from step 8.
    - After `git add REVIEW.md`, `git cat-file -s :REVIEW.md` prints a number under 24000, or a larger one only because of earlier review guidance you kept whole.

11. **Commit** the files from steps 4 to 9, with a message naming the pack and its commit, in the repository's commit style, or in the pack's where step 5 added it. Follow any rule the repository has for commits, such as running its tests first.

12. **C# projects.** Skip this step if the repository has no `.csproj` file. Run every `dotnet` command below in the top folder, with the environment variable `DOTNET_CLI_TELEMETRY_OPTOUT` set to `1` so the .NET tools send no usage data. Where the top folder holds several solution files, name one after the command; run the command as well for each C# project that no solution contains.
    1. **SDK.** The package needs .NET SDK 11.0.100 or later. If `dotnet --version` prints an older one, or a `global.json` pins an older one, change nothing for C#: skip this step and report it.
    2. **Baseline.** Run `dotnet test` and note which tests pass.
    3. **Version.** Use the version your person named, or else the last one `dotnet package search NetAgents.Analyzers --exact-match --format json` lists.
    4. **Reference.** If the top folder has a `Directory.Packages.props` and `dotnet msbuild <any .csproj> -getProperty:ManagePackageVersionsCentrally` prints `true`, versions are managed centrally: add this to that `Directory.Packages.props`, with the version for VERSION:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
         <GlobalPackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       Otherwise add this to the `Directory.Build.props` of the top folder, creating it as `<Project>` and `</Project>` around it if it is missing:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
         <PackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       The condition keeps the package away from projects in other languages, where its rules don't apply. A `Directory.Build.props` in a subfolder hides the top one from the projects below it, and so does a `Directory.Packages.props` in a subfolder when versions are managed centrally. Unless such a file already imports the one above it, add this as the first line inside its `<Project>`, writing `Directory.Packages.props` for `Directory.Build.props` in a `Directory.Packages.props`, and tell your person what else the file above now brings to those projects:

       ```xml
       <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />
       ```

    5. **Coverage.** Run `dotnet restore`. For every `.csproj`, `dotnet msbuild <project> -t:ResolveLockFileAnalyzers -getProperty:AnalysisModeStyle -getItem:Analyzer` must print `AllEnabledByDefault` and an analyzer path ending in `NetAgents.Analyzers.dll`. Once every C# project passes, commit the reference, with any `packages.lock.json` the restore changed.
    6. **First builds.** Run `dotnet build`. The package formats the code and applies its fixes during the build, names every file it rewrote, and fails on what is left. Existing code usually fails at first, often with many errors. Commit your own edits before each build: whatever a build then changes is an automatic rewrite. Read it with `git diff`, note each change it makes to behaviour or a public API, and commit it on its own, marked breaking where it makes such a change and the repository records breaking changes in commits; don't commit changes inside a git submodule, but report them. Then, one build at a time:
       - `NETAGENTS0014` names a project setting that conflicts with the package, such as `<Nullable>disable</Nullable>` or a `NoWarn` that names its rules; `NETAGENTS0013` names a value in `.editorconfig` or `.globalconfig` that does; `NETAGENTS0043` names a suppression in the code, such as `#pragma warning disable`. Remove it, commit the removal, and build again.
       - When the build says automatic formatting failed and lists errors, fix those by hand, often missing documentation of public members, so that formatting can finish.

       When the build says it rewrote files before it failed on diagnostics no fix repairs, what is left is for the next two steps.
    7. **Tell your person the size of the job** before fixing anything else by hand: how many errors are left, of which rules, in how many files, and which projects the count leaves out because a project they depend on fails. If no one can answer, go on.
    8. **Fix the rest by hand.** Never suppress or weaken a rule: no `#pragma warning disable`, `[SuppressMessage]`, `NoWarn`, lowered severity or changed package setting. A fix that changes behaviour or a public API, such as a public name, a signature, an exception type or a stored format, needs your person's yes. If no one can answer, make it in a commit of its own that says what it changes, marked breaking where the repository records breaking changes in commits, and amend that commit with any fix a build then asks for in the code it changed, so your person can drop it whole. List the severity overrides in `.editorconfig` or `.globalconfig` that no `NETAGENTS0013` named, and the project settings the package overrides without a word, such as `TreatWarningsAsErrors` set to `false`, and leave them as they are.
    9. **Tests.** Run `dotnet build` and `dotnet test`. The build must pass, and every test that passed in the baseline must still pass. If either fails and you can't fix it without weakening a rule, stop and report it.
    10. **Agent rules.** Insert the text of `pack/AGENTS.csharp.md` in `AGENTS.md` after `<!-- netagents-pack end working -->`, or after `<!-- netagents-pack end commits -->` if you added that block, with a blank line before it. Add to the repository rules in `REVIEW.md` a rule saying a simpler alternative must never weaken what `NetAgents.Analyzers` enforces: no suppressed or lowered rule, no removed reference, no bypass. It needs no ` (unconfirmed)`, since these instructions require it. Correct any repository rule the install made untrue, such as one naming a member the builds renamed, or one saying the repository enforces no lint rules. Copy the repository rules to `AGENTS.md` and each file from step 8 again, check the copies as in step 10, and commit.

13. **Report** to your person as [Report](#report) says.

## Update

Step 3 sends you here when the pack is installed already.

1. In `REVIEW.md`, `AGENTS.md` and each file from step 8, replace every block with the block of the same NAME in the new pack files: `pack/REVIEW.md`, `pack/AGENTS.md`, `pack/AGENTS.commits.md` and `pack/AGENTS.csharp.md`, where the `head` and `rules` blocks are the same in both files that have them. Leave every line outside the blocks as it is: the repository rules, the earlier review guidance and the repository's own text.
2. Add a block that is new to the pack only where the install steps would add it. Remove a block that none of the pack files has any more.
3. Copy `pack/REVIEW-NOTICE.md` again, and put the address and the commit from step 2 in the installed-from line.
4. For C#, keep the package version unless your person asks for another.
5. Check the copies as in step 10. If nothing changed, commit nothing: switch back to the branch you started from, delete the one step 1 made, and say so. Otherwise commit as in step 11, and report as [Report](#report) says, with how the pack text changed.

## Uninstall

1. Read the commits that installed and updated the pack, so that you remove only what they added.
2. Remove every block, its begin and end lines included, from `REVIEW.md`, `AGENTS.md` and the files from step 8, and remove the installed-from line. Remove `REVIEW-NOTICE.md`, the line `@AGENTS.md` from `CLAUDE.md` and the line `@./AGENTS.md` from `GEMINI.md`, and each of those two files if the install created it and nothing else is left in it.
3. For C#, remove the `NetAgents.Analyzers` item group and the `Import` lines step 12 added. The code changes its builds made stay.
4. The repository rules and the earlier review guidance are the repository's own: ask your person whether to keep them.
5. Commit, and report as [Report](#report) says.

## Report

At the end, tell your person:

1. every file you created or changed, and the commits you made;
2. the address and the commit of the pack you installed and, for C#, the package version;
3. the repository rules you drafted, with any you marked unconfirmed;
4. what you could not do, and why: a skipped step, a size limit that does not hold, a build or a test that does not pass;
5. any package the repository publishes from its top folder that would now include the new files, such as an npm package without a `files` list;
6. for C#: each change of behaviour or public API, automatic or by hand, with the commits that hold the ones your person has not approved; each severity override you left; and that everyone who builds the repository, CI included, now needs .NET SDK 11.0.100 or later;
7. that the rules marked †, R1.2, R1.5, R2.4, R3.1, R3.2, R5.1, R5.2, R5.3, E1, E2 and E4, are licensed CC BY-SA 4.0, and that `REVIEW-NOTICE.md` must stay with the rules.
