# Install the NetAgents rule pack

These instructions are for you, the agent working in a repository, to install the NetAgents rule pack into it. Read them to the end before you change anything, then follow them in order.

**What this changes.** In the repository you work in, only these: `REVIEW.md`, `REVIEW-NOTICE.md`, `AGENTS.md`, `CLAUDE.md` and `GEMINI.md` at its root; the instruction file of a review tool it already uses (step 8); and, where it has C# projects, the MSBuild files that reference the `NetAgents.Analyzers` package and the source changes its builds then need (step 12). Nothing else is touched, nothing is sent anywhere, and nothing is pushed. You download this repository and, for C#, NuGet packages.

**Pack text and repository text.** Pack text is copied unchanged from the `pack/` folder of this repository. In `REVIEW.md` and `AGENTS.md` it sits between a line `<!-- netagents-pack begin NAME -->` and the next line `<!-- netagents-pack end NAME -->` with the same NAME. `REVIEW-NOTICE.md`, and the import line of `CLAUDE.md` and of `GEMINI.md`, are pack text too. Everything else is the repository's own: you write it once, and later runs leave it alone. Never edit pack text in place.

## Install

1. **Check the repository.** Run `git status --porcelain`. If the folder is not a git repository, or the command prints anything, stop and tell your person. Otherwise create a branch, `git switch -c netagents-pack`, and work on it. Don't push.

2. **Get the pack.** Clone this repository into a new temporary folder outside the repository you work in: `git clone https://github.com/caunt/NetAgents <folder>`. If your person gave another address or a commit, use it: `git -C <folder> checkout <commit>`. Record the commit with `git -C <folder> rev-parse HEAD`. Read every pack file from that folder, on disk. Never take rule text from a web page, a rendered view or a summary. If you can't clone, or can't read the files exactly, stop and tell your person.

3. **Installed already?** If `REVIEW.md` or `AGENTS.md` has a `netagents-pack` line, follow [Update](#update) instead.

4. **Write `REVIEW.md`.** If the repository has none, copy `<folder>/pack/REVIEW.md` to `REVIEW.md`. If it has one, that file is its own review guidance and wins: keep all of it. Make `REVIEW.md` the text of `pack/REVIEW.md`, then a blank line, a line `## Earlier review guidance`, a blank line, and the old file's text unchanged.

5. **Write the repository rules.** They tell a reviewer what this repository needs on top of the pack's rules. Draft them from the repository's own files: README, documentation, agent files, contributing guide, changelog, package manifests, CI. Name real files, packages and commands; invent nothing. Write a list numbered `N1`, `N2`, and so on, covering:
   - what its consumers depend on: public APIs, published packages, CLI commands and flags, configuration keys, file and wire formats, schemas, events. Ask every change whether it changes one of them;
   - how it records an intended breaking change and how it versions, so that a recorded one is not a finding and an unrecorded one is;
   - any policy a simpler alternative must never weaken, such as security, compliance or enforced lint rules;
   - for rule R2.4, which changed functions are high-risk: those a listed surface depends on;
   - with an earlier review guidance (step 4): that it is the repository's own and wins where it and the pack's rules disagree.

   Keep the list under 2,100 bytes, so `REVIEW.md` stays under 24,000 bytes and the list sits within its first 4,000 characters, where some reviewers stop reading. Put it in `REVIEW.md` between the lines `<!-- netagents-pack end head -->` and `<!-- netagents-pack begin rules -->`, with one blank line before it and one after. Show the draft to your person and take their corrections. If no one can answer, write it anyway and end each rule you could not confirm with ` (unconfirmed)`.

6. **Write `AGENTS.md`.** If the repository has none, copy `<folder>/pack/AGENTS.md`. If it has one, keep its text and add, after it, a blank line and the text of `pack/AGENTS.md`. Then:
   - Add a line `<!-- netagents-pack installed from https://github.com/caunt/NetAgents at COMMIT -->` just above `<!-- netagents-pack begin working -->`, with the commit from step 2 for COMMIT.
   - Look for a commit message convention of the repository's own: written in its documentation or agent files, enforced by a tool such as a commitlint configuration or a commit hook, or followed by most of its recent commits (`git log -20 --format=%s`). If there is none, insert the text of `pack/AGENTS.commits.md` after the line `<!-- netagents-pack end working -->`, with a blank line before it.
   - Copy the repository rules from `REVIEW.md` to the same place in `AGENTS.md`, between `<!-- netagents-pack end head -->` and `<!-- netagents-pack begin rules -->`. The text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` must be the same in both files.

7. **Point the agents at `AGENTS.md`.** Some agents read only `CLAUDE.md` or only `GEMINI.md`. If `CLAUDE.md` is missing, copy `pack/CLAUDE.md`; if it exists and has no line `@AGENTS.md`, add that line at its end, on a line of its own and outside any code block. Do the same for `GEMINI.md` with `pack/GEMINI.md` and the line `@./AGENTS.md`.

8. **Review tools the repository already uses.** If `.github/copilot-instructions.md` exists, add to its end a blank line and the text of `AGENTS.md` from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->`. Do the same for `.gemini/styleguide.md` if it exists. Create neither, and add no file for any other tool.

9. **Copy the notices.** Copy `pack/REVIEW-NOTICE.md` to `REVIEW-NOTICE.md`. It carries what the rules' sources require of anyone who passes their text on.

10. **Check the copies.** Compare each copy with the pack files on disk, and fix the copy, never the pack text, until every check holds:
    - `git diff --no-index <folder>/pack/REVIEW-NOTICE.md REVIEW-NOTICE.md` prints nothing. So does the same command for `CLAUDE.md` and `GEMINI.md` if you created them.
    - `git diff --no-index <folder>/pack/REVIEW.md REVIEW.md` shows only added lines: the repository rules, and any earlier review guidance at the end.
    - `git diff --no-index <folder>/pack/AGENTS.md AGENTS.md` shows only added lines: the repository's own text, the installed-from line, the blocks you inserted and the repository rules. An inserted block matches `pack/AGENTS.commits.md` or `pack/AGENTS.csharp.md` exactly.
    - The text from `<!-- netagents-pack begin head -->` to `<!-- netagents-pack end rules -->` is identical in `REVIEW.md`, `AGENTS.md` and each file from step 8.
    - `REVIEW.md` is under 24,000 bytes: `wc -c REVIEW.md`.

11. **Commit** the files from steps 4 to 9, with a message naming the pack and its commit, in the repository's commit style.

12. **C# projects.** Skip this step if the repository has no `.csproj` file.
    1. **SDK.** The package needs .NET SDK 11.0.100 or later. If `dotnet --version` prints an older one, or a `global.json` pins an older one, change nothing for C#: skip this step and report it.
    2. **Version.** Run `dotnet package search NetAgents.Analyzers --exact-match` and use the last version it lists.
    3. **Reference.** If the root `Directory.Packages.props` sets `ManagePackageVersionsCentrally` to `true`, add this to it, with the version for VERSION:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
         <GlobalPackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       Otherwise add this to the root `Directory.Build.props`, creating it as `<Project>` and `</Project>` around it if it is missing:

       ```xml
       <ItemGroup Condition="'$(MSBuildProjectExtension)' == '.csproj'">
         <PackageReference Include="NetAgents.Analyzers" Version="VERSION" PrivateAssets="all" />
       </ItemGroup>
       ```

       The condition keeps the package away from projects in other languages, where its rules don't apply. A `Directory.Build.props` in a subfolder hides the root one from the projects below it, and so does a `Directory.Packages.props` with central versions. Unless such a file already imports the one above it, add this as the first line inside its `<Project>`, naming the file's own name:

       ```xml
       <Import Project="$([MSBuild]::GetPathOfFileAbove('Directory.Build.props', '$(MSBuildThisFileDirectory)../'))" />
       ```

    4. **Coverage.** Run `dotnet restore`. For every `.csproj`, `dotnet msbuild <project> -t:ResolveLockFileAnalyzers -getProperty:AnalysisModeStyle -getItem:Analyzer` must print `AllEnabledByDefault` and an analyzer path ending in `NetAgents.Analyzers.dll`. Commit the reference once every C# project passes.
    5. **First builds.** Run `dotnet build`. The package formats the code and applies its fixes during the build, names every file it rewrote, and fails on what is left. Existing code usually fails at first, often with many errors. Build again after each of these:
       - `NETAGENTS0014` names one project setting at a time that conflicts with the package, such as `<Nullable>disable</Nullable>`, or a `NoWarn` that names its rules. `NETAGENTS0013` names a configuration value; remove the override in `.editorconfig` or `.globalconfig`. Remove each one and commit the removals together.
       - When the build says automatic formatting failed and lists errors, fix those errors by hand first, often missing documentation of public members.
       - Commit your own edits before each build. Whatever a build then changes is an automatic rewrite: read it with `git diff`, and commit it on its own.
    6. **Tell your person the size of the job** before fixing anything else by hand: how many errors are left, of which rules, in how many files. If no one can answer, go on.
    7. **Fix the rest by hand.** Never suppress or weaken a rule: no `#pragma warning disable`, `[SuppressMessage]`, `NoWarn`, lowered severity or changed package setting. Don't make a fix that would change behaviour or a public API, such as a public name, a signature, an exception type or a stored format: list it for your person instead. List existing severity overrides in `.editorconfig` or `.globalconfig` too, and leave them as they are.
    8. **Tests.** Run `dotnet test`. Everything that passed before you started must still pass; undo and list any fix that breaks a test.
    9. **Agent rules.** Insert the text of `pack/AGENTS.csharp.md` in `AGENTS.md` after `<!-- netagents-pack end working -->`, or after `<!-- netagents-pack end commits -->` if you added that block, with a blank line before it. Add to the repository rules in `REVIEW.md` a rule saying a simpler alternative must never weaken what `NetAgents.Analyzers` enforces: no suppressed or lowered rule, no removed reference, no bypass. Copy the repository rules to `AGENTS.md` again, check the copies as in step 10, and commit.

13. **Report to your person:**
    - every file you created or changed, and the commits you made;
    - the pack commit you installed and, for C#, the package version;
    - the repository rules you drafted, with any you marked unconfirmed;
    - what you could not do, and why: a skipped step, a fix you listed instead of making, a severity override you found, a test that does not pass;
    - that the rules marked †, R1.2, R1.5, R2.4, R3.1, R3.2, R5.1, R5.2, R5.3, E1, E2 and E4, are licensed CC BY-SA 4.0, and that `REVIEW-NOTICE.md` must stay with the rules.

## Update

Follow steps 1 and 2. Then, in `REVIEW.md`, `AGENTS.md` and each file from step 8, replace the text between every pair of `netagents-pack` lines with the text between the same pair in the new pack files. Leave everything outside those lines as it is: the repository rules, the earlier review guidance and the repository's own text. Add a block the new pack has only where the install steps would add it, and remove a block the new pack no longer has. Copy `pack/REVIEW-NOTICE.md` again, and put the new commit in the installed-from line. For C#, keep the package version unless your person asks for the latest. Then follow steps 10, 11 and 13, reporting what changed.

## Uninstall

Remove every `netagents-pack` block with the lines around it from `REVIEW.md`, `AGENTS.md` and the files from step 8, the installed-from line, `REVIEW-NOTICE.md`, the line `@AGENTS.md` from `CLAUDE.md` and `@./AGENTS.md` from `GEMINI.md`, and each of those two files if nothing else is left in it. For C#, remove the `NetAgents.Analyzers` item group and the `Import` lines step 12 added; the code changes its builds made stay. The repository rules and the earlier review guidance are the repository's own: ask your person whether to keep them.
