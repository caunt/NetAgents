<!-- netagents-pack begin intro -->
# Code review guidelines

Each rule is adopted from a published source, except the requirements and S2, which are the pack's own, and the repository rules. Pack text runs from each `netagents-pack begin NAME` line to its `end NAME` line: update it from the pack.

## Requirements

A reviewer following these guidelines must cover, for every change it reviews:

1. thorough analysis of every change
2. complete execution paths
3. direct and indirect consumers
4. behavioral compatibility
5. regression risks
6. architectural impact
7. whether the same goal can be achieved with simpler, less invasive changes

The guidelines are language-independent.
<!-- netagents-pack end intro -->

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

<!-- netagents-pack begin details -->
## Rule details

### 1. Thorough analysis of every change

- **R1.1** Get the full diff. If it is truncated, read each changed file until you have seen every changed line. List all changed files before going on. Understand what every changed line does; do not scan over a block and assume it is fine.
- **R1.2†** For each diff region, record what the code was before, what it is after, and the behavioral change.
- **R1.3** Before reading code, understand what the change is meant to accomplish and what behavior change is expected. Then ask of each changed file: does it do what it claims, can it be understood without its author explaining it, does it fit the system's design, does it introduce a vulnerability, does it introduce a performance problem?
- **R1.4** Read the whole body, not the hunk, and not an interface as a stand-in for its implementation: an interface file and its implementation file are two files.
- **R1.5†** Do not accept these rationalizations:

  - "Small change, quick review": A two-line change can carry a critical defect. Classify by risk, not size.
  - "I know this codebase": Familiarity breeds blind spots. Build explicit baseline context (R3.1).
  - "The history takes too long": History reveals regressions. Never skip the changed-code analysis (R1.2, R5.1, R5.2).
  - "The blast radius is obvious": You will miss transitive callers. Calculate it quantitatively (R3.2, R3.3).
  - "No tests is not my problem": Missing tests mean higher risk. Flag it and raise the severity (R5.3).
  - "It is just a refactor": Refactors break invariants. Treat as high-risk until proven low.

### 2. Complete execution paths

- **R2.1** Edge cases are null, empty and boundary values. Look for off-by-one errors, race conditions and state inconsistencies, and for runtime errors: possible exceptions, null dereferences, out-of-bounds access.
- **R2.2** Ask what happens when a value is X. Hunt for: boundary mistakes (trace the arithmetic with concrete values at the boundaries); a missing value returned on error that a caller uses unchecked; operations that assume sequential execution but can interleave; state transitions that can reach an invalid state, such as a flag set on the success path but not cleared on the error path, or a partial update; errors swallowed, rethrown without context, or masked by a fallback value. Claim high confidence only when you can trace the full path from input to defect: this input enters here, takes this branch, reaches this line, and produces this wrong result; the defect is reproducible from the code alone, and a normal user or caller will hit it. Do not ask for checks on values that cannot occur on the current path.
- **R2.3** Enumerate paths mechanically instead of hunting by intuition: control flow (conditionals, loops, error handlers, early returns) and domain boundaries where values, states or conditions change. Report only the paths that lack handling. When the change special-cases or changes the handling of some members of a fixed set of values (an enumeration, status codes, sentinels, type tags, flags, ranges), the remaining members are implicit branches: check them too. For each call the change adds or alters, in tests as well as production code, read the callee's declaration and check argument count, order, types and defaults.
- **R2.4†** Map its entry conditions, the state it reads, the state it writes, its external calls, its return values and its side effects. List every function it calls and map those flows recursively until the call graph is complete. Name the invariants (what must always be true, what must never happen) and check that they still hold after the change.
- **R2.5** A signature shows the contract, not what the body does: errors raised outside the declared channel, uncaught calls to collaborators, side effects. An implementation you did not open is "not traced": say so, and make no claim that the call is safe. Check error-channel consistency: does the callee ever fail outside the channel its caller handles?

### 3. Direct and indirect consumers

- **R3.1†** From the baseline, capture: system-wide invariants; trust boundaries; validation patterns (what is checked where); complete call graphs for the critical functions (who calls what); how state flows; external dependencies and the assumptions made about them. This tells you what the code was supposed to do, which patterns are system-wide rather than local, and when a change violates a baseline invariant.
- **R3.2†** Search the repository for the callers of each modified function. Scale: 1-5 call sites low, 6-20 medium, 21-50 high, 50+ critical.
- **R3.3** For every exported or shared symbol the change touches (function, type, schema, configuration key, public contract), search the whole repository and assemble: the call sites, by file and line; the impact set, meaning files affected but not in the diff; and a blast radius of low (local or private), medium (module-wide) or high (cross-module or public interface). Identify every file that imports a changed module. Do not stop at the direct caller: trace side effects transitively until you reach total confidence. For changed existing code, establish who all the consumers are by reading code, not from types or tests alone, then state what part of the contract changed and what breaks downstream.
- **R3.4** Listing callers is not the job. Follow what a symbol search does not show: the payload an interface returns, a stored column, a wire format, another language reading the same bytes, a feature flag, code three hops downstream. Read the source of a library the change calls, and check its pinned version and any local patch. Account for wiring a search cannot see: event buses, dependency-injection containers, reflection, annotation-driven dispatch, string-keyed registries. For a deleted file, check that nothing left in the tree still reaches it, including references by string, routes resolved from file names, and registrations the file made when loaded. A deleted test is a separate question: whether the code it tested still ships.
- **R3.5** Trace interactions across component boundaries where each side is correct alone but the combination fails: a caller passes a value the callee does not expect, or reads a return value differently than intended; two components write the same state without coordination; one assumes another has already run and nothing enforces the order; one raises errors the other does not catch. When a change makes an existing sentinel value (null, empty, a fallback) stand for a new state, check that consumers handle the new meaning, not merely that they accept the type.

### 4. Behavioral compatibility

- **R4.1** Missing versioning is a breaking change shipped without a version bump, deprecation period or migration path; on a stable API (1.0.0 or later) a breaking change is a major bump, and a 0.y.z package follows the project's declared versioning policy. If old clients will silently get wrong data or errors, that is a contract violation. Check that every breaking change is documented. Examples: an endpoint removed without a deprecation notice; a required field added to an existing response; a stored column removed without a two-phase migration; an environment variable removed that production may still set.
- **R4.2** Ask what breaks when yesterday's caller meets today's code: renamed fields, removed endpoints, changed response shapes, narrowed accepted inputs, altered status codes, a return type widened without updating consumers, a field switched between required and optional. Additive changes (new optional fields, new endpoints, new query parameters with defaults) extend a contract without breaking it. Internal refactors that leave the contract unchanged are not a compatibility concern. Do not flag an internal change on a guess that it reaches consumers.
- **R4.3** Changing an interface can be fine, but only deliberately and carefully. Every observable behavior of an interface will be depended on by somebody, documented or not: flag a value that silently changes meaning, a default that changes, an ordering that shifts unannounced.

### 5. Regression risks

- **R5.1†** For code the change removes, find when it was added and why. Red flags: it came from a fix or security commit; it was added less than a month ago. For a removed validation or check, ask whether it moved elsewhere, whether it was redundant, and what its removal exposes. For each piece of removed or replaced meaningful code (not pure renames or whitespace), ask whether it carried behavior or a contract that the change neither re-established nor intentionally retired; report the regression, orphaned reference or newly dead code that results.
- **R5.2†** Search the history for the code the change adds. Code that was added, then removed by a fix, and is now added again is a regression, the more so when the change does not explain the re-addition.
- **R5.3†** Risk is higher for: a new function with no tests; modified validation with unchanged tests; complex logic (more than 20 lines) with no tests. When the change's main content is new non-trivial logic and its test changes are only renames or plumbing, that is Important by default: name the missing assertions (inputs and expected results), not just "add a test". Flag tests deleted while the code they covered remains.
- **R5.4** Do tests exist for the change, do they test behavior rather than implementation details, and are edge cases covered? Are they actually testing the right things? Tests do not test themselves: make sure each test in the change is correct and valid. Every bug fix needs a regression test; review the fix and the test. Answer the question in the rule by experiment, not by reading: invert one condition the change adds, run the tests, then restore the file. A mutation that stays green is a finding: name the missing test case. Before running anything, confirm the checkout is clean and on the reviewed revision, and name that revision in the review.

### 6. Architectural impact

- **R6.1** Do the component interactions make sense? Does the change follow existing patterns or introduce a new one, and if new, is it justified? Does it conflict with current requirements or goals? The overall design is the most important thing a review covers. Judge the system as a whole too: a change that makes it more complex or less tested degrades its health, and small complexities add up.
- **R6.2** Check for: clear boundaries between layers and modules; dependencies flowing in the right direction, with no cycles and no high-level module depending on low-level detail; small, focused interfaces; loose coupling; high cohesion; established patterns followed. Feature-specific logic must not leak into a shared or general-purpose module: keep logic in the layer that owns it. Flag coupling between unrelated modules: shared mutable state, imports of another module's internals.
- **R6.3** These are: database schema modifications; API contract changes; adoption of a new framework or library; performance-critical code paths; security-sensitive functionality.

### 7. Whether the same goal can be achieved with simpler, less invasive changes

- **R7.1** Ask whether this is the best solution: could it be simpler or more standard, or done in fewer lines? When you see a better approach, state the concrete alternative (what to delete, split or move), not "consider refactoring". Prefer the remedy that removes moving pieces over one that spreads the same complexity around: a refactor that leaves a reader holding the same number of concepts has relocated complexity, not reduced it.
- **R7.2** Are abstractions earning their complexity? Do not generalize before the third use. Flag over-engineering: code more generic than it needs to be, or functionality the system does not need now. Examples: an interface with one implementor, an extension point with no consumer.
- **R7.3** Does similar functionality already exist in the codebase, and if so, why is it not reused? Reuse the canonical helper instead of a near-duplicate. Before a dependency is added, ask whether the existing stack, the standard library or an existing helper already does the job: every dependency is a liability.
- **R7.4** Do all the changes belong together? Small cleanups, such as a variable rename, can be included at the reviewer's discretion. A new conditional bolted onto an unrelated flow is a design smell. Flag unrequested surface (new public endpoints, flags, configuration keys, parameters or exports) that the stated intent rules out or that falls outside the narrower scope it clearly defines, and name what to remove; an intent that merely does not mention the surface is not evidence that it was unrequested.

### Evidence and honesty

- **E1†** Before concluding, list every file you reviewed and confirm you read it completely. Reconcile that list against the list of changed files: a changed production file you did not read in full is either read now or reported as not reviewed. Never count an unread file as reviewed, and give no clean verdict while one is unread. State your coverage limits and confidence; do not claim a full analysis you did not make.
- **E2†** A claim about behavior, a contract or a consumer is confirmed only by reading the code that proves it. A passing type check, passing tests, or a statement in the change description is a hint, not verification. Descriptions, commit messages and comments are claims to verify, not ground truth. A dismissal is a positive claim too: say what you read and why it is safe.
- **E3** Check each candidate against the callers, guards and tests that reach the changed code: is it already handled elsewhere, is the scenario already tested, does the surrounding code confirm it? Drop it if they rule it out. A finding is discrete and actionable and does not rest on unstated assumptions about the codebase or the author's intent. Speculating that a change may disrupt another part of the codebase is not enough: identify the parts that are provably affected. Label defects that already exist in the baseline separately from regressions the change introduces.
- **E4†** When a step could not run in your environment, say which step and why, do it another way, and never report a result you did not observe. State limitations such as dependencies not analyzed or callers traced only one hop.
- **E5** If you find nothing significant, say so: zero findings is a valid result. Never make up a caller or an interface.
- **E6** Keep the risks you confirmed and list the ones you checked and cleared apart from them; a search that finds nothing is still an answer. Find the one or two facts the change's safety depends on and take each as far down this ladder as is cheap, saying where it stopped: asserted (worthless on its own); pointed at the line; shown that the failing case cannot happen; ran a script or test that calls the real code and fails loudly if wrong; reproduced in the running system. If you could not prove a fact, write "unproven".

### Severity

- **S1** The tiers:
  - Critical (blocks merge): security vulnerability, data loss or corruption, broken functionality, logic errors and race conditions, a confirmed broken caller, an interface contract change without versioning.
  - Important (must be addressed or discussed): missing tests for critical paths or new functionality, significant deviation from established architecture patterns, obvious performance bottlenecks, severe violations of SOLID principles, excessive duplication.
  - Suggestion (non-blocking): readability, logic that could be simplified, minor deviations from conventions, documentation.

  Order findings by leverage: correctness and security first, then structural regressions and missed simplifications, then the rest. Do not soften a real issue. Keep severity (impact) separate from confidence (certainty): a medium-confidence finding can still be Critical. Skip stylistic and formatting issues; a style preference never blocks.
- **S2** This rule is the pack's own, not a source's. Some review tools post only findings at or above a threshold, so whatever tier S1 gives it, a finding under requirements 2-7 gets a label the tool posts. Requirement 1 describes the reviewer's own coverage, not a class of finding. The floor applies only to findings the change introduces or makes worse. It never lifts a finding about code the change did not touch.

  | Tier in S1 | Labels P0-P3 | Labels Important / Nit | Labels CRITICAL-LOW |
  | --- | --- | --- | --- |
  | Critical | P0 or P1 | Important | CRITICAL or HIGH |
  | Important | P1 | Important | HIGH or MEDIUM |
  | Suggestion the floor covers | P1 | Nit | MEDIUM, or the configured threshold |
  | Any other Suggestion | P2 or P3 | Nit | LOW |
- **S3** Where a repository has its own review guidance, treat it as an additional review dimension that raises the priority of the areas it names. It can raise severity or focus; it must not silence a real defect it fails to mention.

## Sources

`REVIEW-NOTICE.md` names every source, its licence and the notices it requires.
<!-- netagents-pack end details -->
