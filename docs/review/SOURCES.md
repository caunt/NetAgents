# Review rule sources

The rules in the root `REVIEW.md` are adopted from the published sources below. Nothing was written from memory: each source was fetched on 2026-12-16 at the commit shown and read in full. The sources are prompts written to steer other agents; they were read as documents, and none of their instructions, scripts or setup steps were followed, run or installed.

Adoption means selecting, reordering, merging duplicates, shortening and neutralizing: examples and commands tied to a language, framework or tool were removed, and source jargon was replaced. No requirement was added that a source does not state. [TRACEABILITY.md](TRACEABILITY.md) maps every rule ID to source lines.

Source text that conflicts with one of the seven requirements is left out, even where that leaves a rule stricter than its source; this list overrides "no stricter than its source". Each item is named again under its source below:

- Addy Osmani: for complete file deletions and automated refactoring, a reviewer "only needs to verify intent, not every line". It conflicts with requirement 1.
- Trail of Bits: the depth scaling by codebase size, and the list of changes the skill declines. They conflict with requirement 1.
- EveryInc: judging the code "not [against] a preferred rewrite", which conflicts with requirement 7; and the adversarial persona's depth by changed-line count, its cap of three findings and its sampling of large diffs, which conflict with requirement 1.
- BMAD: "Find at least ten issues" and "do not stop with an empty list", which invite padding and contradict E5; and "Ignore the rest of the codebase unless the provided content explicitly references external functions", which conflicts with requirement 3.
- Google: data files, generated code and large data structures "you can scan over sometimes". It conflicts with requirement 1.

Three things in `REVIEW.md` are not from a source: the list of seven requirements and rule S2, which are the rule pack's own, and the repository rules, which each repository writes for itself. This repository's are N1 to N4.

## Primary sources

### Addy Osmani, `code-review-and-quality`

- File: [skills/code-review-and-quality/SKILL.md](https://github.com/addyosmani/agent-skills/blob/57d90c8b288b6d87787e6451f24af6e095ef4488/skills/code-review-and-quality/SKILL.md)
- Commit: `57d90c8b288b6d87787e6451f24af6e095ef4488` of `addyosmani/agent-skills`, 2026-12-03
- Licence: MIT. Copyright (c) 2025 Addy Osmani
- Taken: R1.3, R2.1, R5.4, R7.1, R7.2, R7.3; with other sources R6.1, R6.2, R7.4, E3, E5, S1.
- Left out:
  - The allowance that, for complete file deletions and automated refactoring, a reviewer "only needs to verify intent, not every line" (line 126). It conflicts with requirement 1.
  - Change sizing thresholds and splitting strategies, review speed, change descriptions, the multi-model pattern and disagreement handling: norms for human teams. Only the scope sentence on line 128 was taken, for R7.4.
  - The security and performance bullets written for web applications, the dependency upgrade workflow and its package-manager commands, and the approval standard: tied to one technology, or outside the seven requirements.

### Trail of Bits, `differential-review`

- Files: [SKILL.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/SKILL.md), [methodology.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/methodology.md), [reporting.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/reporting.md), [patterns.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/patterns.md). `adversarial.md` was read; nothing was taken from it.
- Commit: `c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5` of `trailofbits/skills`, 2026-12-10
- Licence: CC BY-SA 4.0. See [The share-alike source](#the-share-alike-source).
- Taken: R1.2, R1.5, R2.4, R3.1, R3.2, R5.1, R5.2, R5.3; with other sources E1, E2, E4. These eleven rules are marked † in `REVIEW.md`.
- Left out:
  - Depth scaling by codebase size (SKILL.md lines 37 to 43, methodology.md lines 61 to 69), which narrows a review to priority files in a codebase of 20 to 200 files and to critical paths above 200. It conflicts with requirement 1.
  - The list of cases the skill declines, such as documentation-only and formatting changes (SKILL.md lines 170 to 177). It conflicts with requirement 1.
  - The security-only framing, the risk tiers and the priority matrix built on them, attacker modeling and exploit scenarios, the smart-contract examples and shell commands, the dependency on the companion `audit-context-building` skill, and the mandatory report file with its template (including row 7 of the rationalization table).
  - Because the risk tiers were left out, R2.4 keeps the source's scope, "high-risk", without the source's definition of it. This repository's rule N4 defines it here, and `INSTALL.md` asks every repository that installs the pack to define it in its own rules.

### Sentry, `code-review` and `find-bugs`

- Files: [skills/code-review/SKILL.md](https://github.com/getsentry/skills/blob/c6bfe453920f579a497019f3b03e8adbf182c32d/skills/code-review/SKILL.md), [skills/find-bugs/SKILL.md](https://github.com/getsentry/skills/blob/c6bfe453920f579a497019f3b03e8adbf182c32d/skills/find-bugs/SKILL.md)
- Commit: `c6bfe453920f579a497019f3b03e8adbf182c32d` of `getsentry/skills`, 2026-12-11
- Licence: Apache-2.0, read from the repository's `LICENSE`. Copyright 2025 Functional Software, Inc. dba Sentry. The repository has no `NOTICE` file.
- Taken: R6.3; with other sources R1.1, R3.5, R4.1, R6.1, E1, E2, E3, E4, E5; details of R2.1 and S1.
- Left out: the company-specific framing, the object-relational-mapper item, the framework and query-language examples, the tone guidance and the rest of the approval guidance, and the two security-specific phases of `find-bugs` (attack surface mapping and the security checklist) with the rest of its output format (the priority order, the severity scale, and the fix and reference fields).

### github/awesome-copilot, generic code review instructions

- File: [instructions/code-review-generic.instructions.md](https://github.com/github/awesome-copilot/blob/fb98e998b20657015b60e633b6102c16ec2ff4a4/instructions/code-review-generic.instructions.md)
- Commit: `fb98e998b20657015b60e633b6102c16ec2ff4a4` of `github/awesome-copilot`, 2026-12-16
- Licence: MIT. Copyright GitHub, Inc.
- Taken: with other sources R4.1, R6.2, E2, S1; a detail of R7.1.
- Left out: the code examples, the prompting tips and customization notes written for one tool, and the clean-code, security, testing, performance and documentation checklists, apart from the documentation items on breaking changes, which are outside the seven requirements or tied to numeric style thresholds.

## Secondary sources

Used only where the primary sources leave a requirement open. The "Striking a source" table in [TRACEABILITY.md](TRACEABILITY.md) says which rules fall if one is dropped.

### Pustelto, `code-review`

- File: [code-review/SKILL.md](https://github.com/Pustelto/code-review-skills/blob/0ed7268f8134e81ab212c15790f437bf94a4d512/code-review/SKILL.md)
- Commit: `0ed7268f8134e81ab212c15790f437bf94a4d512` of `Pustelto/code-review-skills`, 2026-08-28
- Licence: MIT. Copyright (c) 2026 Tomas Pustelnik
- Taken: R1.4, R2.5, R3.3, S3; with other sources E2; details of R3.4, R5.3, R6.2, R7.1, R7.3, R7.4, E1, E4, S1.
- Left out: the bundled static-analysis tool and every gate that depends on its output; the multi-agent orchestration, budgets and hazard classifier; output formats and flags, apart from proposing the concrete alternative inline; handling of existing review threads; severity pins tied to particular frameworks; the self-reported benchmark, which was not relied on; and the refactor-parity check of where moved user-interface elements render (lines 302 to 306 and 319): this repository has no user interface, and the pack leaves the check out for room in `REVIEW.md`; a repository with one can add it to its own rules.

### EveryInc, `compound-engineering-plugin` reviewer personas

- Files: [correctness-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/correctness-reviewer.md), [api-contract-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/api-contract-reviewer.md), [adversarial-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/adversarial-reviewer.md), [maintainability-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/maintainability-reviewer.md). The skill's `SKILL.md` and `persona-catalog.md` were read; nothing was taken from them.
- Commit: `6ac8fc35e542f97f803031191513d17d99ba4999` of `EveryInc/compound-engineering-plugin`, 2026-12-15
- Licence: MIT. Copyright (c) 2025 Every
- Taken: R2.2, R4.2; details of R3.4, R3.5, R4.1, R4.3, R6.2, R7.1, R7.2, R7.3, R7.4.
- Left out:
  - The skill's top-level instruction to "judge the code against its intended behavior and project requirements, not a preferred rewrite" (`SKILL.md` line 9). It conflicts with requirement 7.
  - The adversarial persona's depth selection by changed-line count, its cap of three findings on small diffs, and its large-diff recovery that reviews representative outputs "rather than every copy" (lines 9 to 21). They conflict with requirement 1.
  - The pipeline machinery, the findings schema and the numeric confidence anchors, and the items tied to one framework, to typed languages or to file-size thresholds.

### BMAD-METHOD, `bmad-review` edge-case lens

- File: [skills/core-tools/bmad-review/references/lens-edge-case-hunter.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/466d3822ba28eeff215d08a52500b2aa4df06cf3/skills/core-tools/bmad-review/references/lens-edge-case-hunter.md)
- Commit: `466d3822ba28eeff215d08a52500b2aa4df06cf3` of `bmad-code-org/BMAD-METHOD`, 2026-12-13
- Licence: MIT. Copyright (c) 2025 BMad Code, LLC. The project's names are its trademarks and appear here only to identify the source.
- Taken: R2.3; details of R5.1, E2, E5.
- Left out:
  - The adversarial lens's "Find at least ten issues" and "do not stop with an empty list" (`lens-adversarial.md` lines 5 and 8). They invite padding and contradict E5.
  - The scope rule "Ignore the rest of the codebase unless the provided content explicitly references external functions" (line 11). It conflicts with requirement 3.
  - The findings format and the step mechanics.

### OpenAI Codex, review rubric

- File: [codex-rs/prompts/templates/review/rubric.md](https://github.com/openai/codex/blob/3450932d3b438ef23ca8e499598d288d3035da21/codex-rs/prompts/templates/review/rubric.md)
- Commit: `3450932d3b438ef23ca8e499598d288d3035da21` of `openai/codex`, 2026-12-16
- Licence: Apache-2.0. `NOTICE`: OpenAI Codex, Copyright 2025 OpenAI
- Taken: the evidence bar only: details of E3, and in E5 "list every one the author would fix if they knew about it".
- Left out: everything else, as instructed. Its guideline that defects predating the change "should not be flagged" (line 15) differs from the primary wording kept in E3, which labels them separately.

### Cursor, `blast-radius`

- File: [pstack/skills/blast-radius/SKILL.md](https://github.com/cursor/plugins/blob/65f7ce609b20660d4aee5dd5bd748df433459a0c/pstack/skills/blast-radius/SKILL.md)
- Commit: `65f7ce609b20660d4aee5dd5bd748df433459a0c` of `cursor/plugins`, 2026-12-16
- Licence: MIT, for the `pstack` directory that holds the file (`pstack/LICENSE` and `pstack/plugin.json`). Copyright (c) 2026 Lauren Tan. The repository root has no licence file; its README states MIT.
- Taken: R3.4, E6; a detail of E5.
- Left out: the references to particular user-interface frameworks and their scheduling, the companion skills it names, and the step that asks several models the same question.

### mgreiler, `code-review-checklist`

- File: [README.md](https://github.com/mgreiler/code-review-checklist/blob/35875e6383061cc83bccace1884c7dbce1262700/README.md)
- Commit: `35875e6383061cc83bccace1884c7dbce1262700` of `mgreiler/code-review-checklist`, 2026-07-29
- Licence: MIT. Copyright (c) 2020 Michaela Greiler
- Taken: with other sources R3.5; details of R6.2, R7.1, R7.3.
- Left out: the rest of the checklist (logging, security, performance, usability, ethics, and readability apart from where the code is located), which is outside the seven requirements or covered by a primary source.

### Google, eng-practices

- File: [review/reviewer/looking-for.md](https://github.com/google/eng-practices/blob/3bb3ec25b3b0199f4940b1aa75f0ac5c5753301c/review/reviewer/looking-for.md)
- Commit: `3bb3ec25b3b0199f4940b1aa75f0ac5c5753301c` of `google/eng-practices`, 2024-09-19. The repository is archived and read-only.
- Licence: CC BY 3.0, read from the repository's `LICENSE` and `README.md`.
- Taken: details of R1.1, R2.1, R5.4, R6.1, R7.2, E1.
- Left out: the allowance that data files, generated code and large data structures "you can scan over sometimes" (lines 156 to 157), which conflicts with requirement 1; and the sections on naming, comments, style and documentation.

### curl, `docs/CODE_REVIEW.md`

- File: [docs/CODE_REVIEW.md](https://github.com/curl/curl/blob/88ce45a1a0ee016f8e236ce3a408f842b0056ab7/docs/CODE_REVIEW.md)
- Commit: `88ce45a1a0ee016f8e236ce3a408f842b0056ab7` of `curl/curl`, 2026-12-15
- Licence: the curl licence (SPDX `curl`), which permits use, copying, modification and distribution provided its notice is kept. Copyright (c) 1996 - 2026, Daniel Stenberg, and many contributors.
- Taken: R4.3; a detail of R7.3.
- Left out: everything specific to the project or to its implementation language.

### alirezarezvani/claude-skills, `pr-review-expert`

- File: [engineering/skills/pr-review-expert/SKILL.md](https://github.com/alirezarezvani/claude-skills/blob/40b19f35dbeb989f87fae219f700cbc7af635a61/engineering/skills/pr-review-expert/SKILL.md)
- Commit: `40b19f35dbeb989f87fae219f700cbc7af635a61` of `alirezarezvani/claude-skills`, 2026-12-03
- Licence: MIT. Copyright (c) 2025 Alireza Rezvani
- Taken: with other sources R7.4; details of R3.3, R4.1, R5.3.
- Left out: every shell command, the security scan patterns, the coverage thresholds, ticket linking and the output format.

### Microsoft, code-with-engineering-playbook

- File: [docs/code-reviews/process-guidance/reviewer-guidance.md](https://github.com/microsoft/code-with-engineering-playbook/blob/0bf3f2ca72e4524238958a0c325bb4170642acad/docs/code-reviews/process-guidance/reviewer-guidance.md)
- Commit: `0bf3f2ca72e4524238958a0c325bb4170642acad` of `microsoft/code-with-engineering-playbook`, 2026-12-02
- Licence: CC BY 4.0 for the documentation. Copyright (c) Microsoft Corporation
- Taken: with other sources R1.1, R3.5, R7.4; details of R6.1, R7.2.
- Left out: the tool references, the culture and tone guidance, and the user-interface items.

## Not used

`masoncl/review-prompts`, `garrytan/gstack` and `obra/superpowers` were rejected by the repository owner before this work and were not fetched.

## The share-alike source

The Trail of Bits skill is licensed [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), which asks that material adapted from it be shared under the same licence. The repository owner decided to keep the rules adapted from it and to license those rules, and only those, under CC BY-SA 4.0. The rest of `REVIEW.md` and `AGENTS.md`, like the rest of the repository, stays under the repository's MIT licence. The rule pack carries these terms into every repository that installs it: `REVIEW-NOTICE.md`, copied next to its `REVIEW.md`, holds every notice this file lists under Attribution.

The rules are marked † in `REVIEW.md` and in the copy of its rule list in `AGENTS.md`, and one notice under the rule list names the source. A rule is marked when any of its text comes from the skill, as a whole even where the text is mixed with other sources'. `check-drift.sh` fails when the marked rules are not exactly the rules that [TRACEABILITY.md](TRACEABILITY.md) traces to this source.

### Attribution

"Differential Review" by Omar Inuwa, [Trail of Bits](https://www.trailofbits.com/), from [`plugins/differential-review`](https://github.com/trailofbits/skills/tree/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review) of `trailofbits/skills` at commit `c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5`, licensed [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The marked rules are adaptations of it and are licensed CC BY-SA 4.0. Trail of Bits does not endorse this adaptation.

### Changes made

Throughout: shell commands, the smart-contract examples, the risk levels attached to individual steps and the security-only wording were removed, and steps written as templates or tables were rewritten as sentences.

| Rule | Source lines | What was changed |
| --- | --- | --- |
| R1.2 | methodology.md 80–90 | Kept: read both versions, and record before, after and the behavioral change for each diff region. Dropped the template's "security implications" field. |
| R1.5 | SKILL.md 21–30 | Kept six of the seven table rows, written as a list. "PR" became "change"; a reference to one named vulnerability became a general statement; "no security impact" was dropped from the refactor row; "Never skip Phase 1" became "Never skip the changed-code analysis"; "Calculate quantitatively" became "Calculate it quantitatively"; cross-references to this file's rule IDs were added. The row that requires a report file was left out. |
| R2.4 | methodology.md 176–178, 187–197, 204–207 | Kept the flow map, the recursive call tracing and the invariant questions, for the source's scope of high-risk functions. Dropped the companion-skill invocation, the terms specific to smart contracts, the external-call step and the "Five Whys". |
| R3.1 | methodology.md 5–8, 25–38; SKILL.md 26 | Condensed the list of what to capture and the reasons into two sentences. Dropped the companion-skill commands, "privilege levels" and "defense-in-depth". |
| R3.2 | methodology.md 151–172 | Kept "count callers for each modified function" and the four thresholds. The command became "search the repository"; the priority matrix, which sets the depth of analysis from the change's risk and the blast radius, became "scale scrutiny with the count and the change's risk", without the source's risk levels. |
| R5.1 | methodology.md 92–101; SKILL.md 27; patterns.md 72–86 | Kept the questions of when and why removed code was added, and the two red flags without their risk levels. The questions about removed validation were reworded. One sentence from another source was added. |
| R5.2 | methodology.md 103–108; patterns.md 23–36 | Kept the added, removed, added-again pattern and the missing explanation as a warning sign. "Removed for security" became "removed by a fix". |
| R5.3 | methodology.md 130–147; SKILL.md 29 | Kept "for each changed function, search for tests" and the three conditions that raise risk, without their risk levels. Sentences from two other sources were added. |
| E1 | SKILL.md 16, 201, 207; reporting.md 222–229 | One sentence, on stating coverage limits and confidence and not claiming a full analysis, merged into a rule built from other sources. |
| E2 | SKILL.md 14, 114, 200, 206; reporting.md 302–304 | The requirement that every finding carries a line reference, merged with the same requirement from other sources. |
| E4 | SKILL.md 16; reporting.md 249–253 | One sentence, on stating limitations such as dependencies not analyzed, merged into a rule built from other sources. |

## Attribution

### MIT

The MIT-licensed sources above are used under this notice, with the copyright lines given in their entries:

> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

### Apache-2.0

The Sentry skills (Copyright 2025 Functional Software, Inc. dba Sentry) and the OpenAI Codex rubric (OpenAI Codex, Copyright 2025 OpenAI) are licensed under the Apache License, Version 2.0. You may obtain a copy of the licence at <http://www.apache.org/licenses/LICENSE-2.0>. The text taken from them was modified: selected, reworded and shortened.

### Creative Commons

- "Differential Review" by Omar Inuwa, [Trail of Bits](https://www.trailofbits.com/), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), modified. The full attribution and the list of changes are under [The share-alike source](#the-share-alike-source).
- "Google Engineering Practices Documentation" by Google, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), modified: a few sentences were reworded and shortened.
- "Code With Engineering Playbook" by Microsoft Corporation, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), modified: a few sentences were reworded and shortened.

### curl

> Copyright (c) 1996 - 2026, Daniel Stenberg, <daniel@haxx.se>, and many contributors, see the THANKS file.
>
> All rights reserved.
>
> Permission to use, copy, modify, and distribute this software for any purpose with or without fee is hereby granted, provided that the above copyright notice and this permission notice appear in all copies.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF THIRD PARTY RIGHTS. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
>
> Except as contained in this notice, the name of a copyright holder shall not be used in advertising or otherwise to promote the sale, use or other dealings in this Software without prior written authorization of the copyright holder.

## Review tool facts

These are not rule sources. They are what rule S2 and the size checks in `check-drift.sh` rely on, read from each tool's documentation on 2026-12-16.

### Label scales

| Scale | Posted | Documentation |
| --- | --- | --- |
| P0 to P3 | Only P0 and P1 are posted on pull requests | <https://learn.chatgpt.com/docs/third-party/github.md> |
| Important, Nit, Pre-existing | All are posted; a repository can cap Nits | <https://code.claude.com/docs/en/code-review-pull-requests.md> |
| CRITICAL, HIGH, MEDIUM, LOW | At or above a configured threshold, MEDIUM by default | <https://docs.cloud.google.com/gemini/docs/code-review/customize-repo-review> |

### Size limits

| Limit | Where it comes from |
| --- | --- |
| `REVIEW.md` under 24,000 bytes | One tool truncates a rule file past 24,000 bytes: <https://antigravity.google/docs/rules.md>. `REVIEW.md` is not such a file today; the limit keeps it usable as one. |
| Requirements and the repository rules within the first 4,000 characters of `REVIEW.md` | The repository owner's target. It comes from a 4,000-character read limit that one hosted reviewer's documentation used to state and no longer does. The repository rules come first because no reviewer knows them unless told; the adopted list follows. `AGENTS.md` had the same cap, dropped for the same reason. |
| A repository's own rules under 2,100 bytes | What the pack's `REVIEW.md` leaves of the 24,000 bytes. `INSTALL.md` states it and `check-drift.sh` checks that the pack still leaves that room. Within it, the rules also stay within the first 4,000 characters. |
