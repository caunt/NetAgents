# Purpose

NetAgents is a rule pack for agent-powered repositories in any language, and an opinionated C#/.NET NuGet package. The rule pack installs shared working and code review rules: `INSTALL.md` tells an agent how, and `pack/` holds the one copy of the text it hands out. This repository uses exactly that text: `REVIEW.md` and `AGENTS.md` are the pack's text plus this repository's own rules, N1 to N4. Change the pack's text in `pack/`, copy it here with `sh docs/review/check-drift.sh --write`, and keep NetAgents specifics out of it. The package, `NetAgents.Analyzers`, makes shared coding standards mandatory for both human-written and agent-generated C#: it automatically formats sources and applies available code fixes during builds, then reports remaining violations as build errors. Strict rules, source changes during builds, and rejection of conflicting settings or suppression of protected diagnostics are intentional product behavior, not defects. Treat [the engineering rules](docs/engineering-rules.md) as the policy reference. Fix implementation bugs and false positives without weakening that policy; do not relax rules, downgrade errors, disable enforcement, or add bypasses unless the user explicitly requests a policy change.

<!-- netagents-pack begin working -->
# Working rules

Before you push a change, have a fresh session or sub-agent that has not seen your work review it against `REVIEW.md`, free to build and run the tests, and fix what it finds. If you can't start one, say so.

In this file and in `REVIEW.md`, the text from each line `<!-- netagents-pack begin NAME -->` to the line `<!-- netagents-pack end NAME -->` with the same NAME comes from the NetAgents rule pack (<https://github.com/caunt/NetAgents>), as do any `netagents-pack installed from` line just above this block and any line `## Earlier review guidance` in `REVIEW.md`. Don't edit any of it by hand: to change pack text, change the pack; to update it, follow the pack's `INSTALL.md` again, which replaces that text and nothing else. Everything else in these files, the repository rules included, is this repository's own, and it wins where it and the pack text disagree, as does the guidance in the repository's other instruction files.
<!-- netagents-pack end working -->

<!-- netagents-pack begin commits -->
## Commits

- Use Conventional Commits: `type(scope): <gitmoji> imperative summary`. Scope is required.
- Match Gitmoji to intent: ✨ feat, 🐛 fix, ♻️ refactor, 📝 docs, ✅ test, 📦 build, 👷 ci, 🔧 chore.
- Mark breaking changes with `!` and a `BREAKING CHANGE:` footer.
<!-- netagents-pack end commits -->

<!-- netagents-pack begin csharp -->
## C# builds

The C# projects build with the `NetAgents.Analyzers` rules. Every build formats their sources, applies the automatic fixes, names each file it rewrote, and fails on any rule violation left. Commit what a build rewrites apart from your own changes. Never bypass a rule: no `#pragma warning disable`, `[SuppressMessage]` or `NoWarn` for it, no lowered severity in `.editorconfig` or `.globalconfig`, no weakened project setting and no removed package reference. Change the code instead, and where that would change behaviour or a public API, ask your person first.
<!-- netagents-pack end csharp -->

<!-- netagents-pack begin head -->
## Code Review Rules

Apply every rule to every change you review. Full text and sources: `REVIEW.md`.

### Repository rules

These are this repository's own rules. They win where they and the rules below disagree.
<!-- netagents-pack end head -->

- N1 Search every change for changes to what package consumers depend on:
  - the package ID `NetAgents.Analyzers`, its version scheme, its folders (`analyzers/dotnet/cs`, `buildTransitive`, `tools/tasks`) and the packed `README.md`
  - diagnostic and suppressor IDs, their severity and their message text, and `src/AnalyzerReleases.Unshipped.md`, from which the shipped severities are generated
  - what each rule reports and what each fix rewrites, thresholds included
  - code fix titles
  - the properties `NetAgents.Analyzers.props` sets, the `MSBuildProjectDirectory` it exposes to analyzers as `build_property.MSBuildProjectDirectory`, the targets `FormatNetAgentsConsumerSource` and `ValidateNetAgentsConsumerPolicy`, and the conditions that raise `NETAGENTS0014`
  - the `FormatProject` task's parameters and the text encoding of its item lists
  - `NetAgents.globalconfig`
  - the formatting cache file, which later versions read
  - build log text: rewritten file names, progress and error messages
  - the minimum SDK, and the frameworks the analyzers and the task target
  - what counts as generated code, and which Razor constructs are checked
- N2 A strictness increase is intentional, not a compatibility defect, when it is recorded: the same change describes it in `docs/engineering-rules.md`, `README.md` or `src/Packaging/README.md`, and its commit or pull-request title is marked breaking with `!`. When a review runs before a commit exists, the file update alone decides. An unrecorded change to a listed surface is still a finding. Versions here are date stamps, so a breaking change recorded this way meets R4.1's versioning requirement. R4.1's migration-path check still applies.
- N3 A simpler alternative must never weaken what the package enforces on consumers' code: it must not relax an engineering rule of `docs/engineering-rules.md`, downgrade an error, disable enforcement or add a bypass. "Rule" here means those engineering rules, not the review rules of this file.
- N4 For R2.4, a changed function is high-risk when a listed surface depends on what it does.

<!-- netagents-pack begin rules -->
### 1. Thorough analysis of every change
- R1.1 See every changed line of every changed file.
- R1.2† Read each changed file in its baseline and changed versions.
- R1.3 Review each changed file for correctness, readability, architecture, security and performance.
- R1.4 Read each changed production file in full, not only its hunks.
- R1.5† Skip no step because a change is small, the codebase is familiar, or it is just a refactor.

### 2. Complete execution paths
- R2.1 Check edge cases and error paths, not only the happy path.
- R2.2 Execute the changed code mentally, tracing inputs and state.
- R2.3 Walk every branch in the changed hunks and every boundary directly reachable from the changed lines.
- R2.4† Map the complete flow of each high-risk changed function.
- R2.5 Read the implementation of each non-trivial in-repository call a changed file delegates to, when it is not in the diff or its blast radius (R3.3) is medium or higher.

### 3. Direct and indirect consumers
- R3.1† Build complete baseline context before reading the diff.
- R3.2† Count each modified function's call sites; scale scrutiny with the count and the change's risk.
- R3.3 Read the call sites of each changed shared symbol; trace past the direct caller until you reach total confidence.
- R3.4 Follow what a symbol search misses.
- R3.5 Flag unintended behavior changes in other components.

### 4. Behavioral compatibility
- R4.1 Flag breaking interface changes that lack versioning, or lack a migration path.
- R4.2 Judge the change as every consumer of the current interface sees it.
- R4.3 Behavior, not only the interface, should stay intact as far as possible.

### 5. Regression risks
- R5.1† Check the history of removed code.
- R5.2† Check whether added code reintroduces code removed earlier.
- R5.3† Look for tests of each changed function; missing tests raise severity.
- R5.4 Ask whether the tests would fail if the behavior regressed.

### 6. Architectural impact
- R6.1 Assess whether the change fits the existing architecture.
- R6.2 Check module boundaries and dependency direction.
- R6.3 Flag changes with long-term impact for senior review.

### 7. Whether the same goal can be achieved with simpler, less invasive changes
- R7.1 Propose the simpler design; don't just flag complexity.
- R7.2 Question complexity and generality not needed now.
- R7.3 Prefer what already exists to new code and new dependencies.
- R7.4 Flag unrelated changes; refactoring plus new behavior is two changes, small cleanups aside.

### Evidence and honesty
- E1† State which files you read in full and which you did not.
- E2† Cite file and line for every finding, from code you read.
- E3 Verify each finding before reporting it.
- E4† Say which areas you could not fully verify, and why.
- E5 Never invent a finding; list every one the author would fix if they knew about it.
- E6 List cleared risks separately; prove the key safety fact.

### Severity
- S1 Rate each finding Critical, Important or Suggestion.
- S2 Give findings the change introduces or worsens under requirements 2-7 a level your tool posts: P1 on a P0-P3 scale.
- S3 Repository guidance may raise priority; it never silences a defect it does not mention.

† Adapted from Trail of Bits, differential-review by Omar Inuwa (https://github.com/trailofbits/skills/tree/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review), commit c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5. The rules marked †, and only those, are licensed CC BY-SA 4.0 (https://creativecommons.org/licenses/by-sa/4.0/).
<!-- netagents-pack end rules -->
