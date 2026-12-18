# Notices for the review rules

`REVIEW.md`, and the copy of its rules in `AGENTS.md`, come from the NetAgents rule pack, <https://github.com/caunt/NetAgents>. The pack's rules are adapted from the published sources below: selected, reordered, merged, shortened and reworded. Their licences ask that these notices go with the text, so keep this file, unchanged, next to `REVIEW.md`.

The rules marked † are licensed [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), like the source they are adapted from (see Share-alike below). The rest of the pack's text is licensed under the MIT licence of the rule pack.

## The rule pack

NetAgents rule pack, Copyright (c) 2026 caunt. MIT licence; its text is under MIT below.

## Sources

Each source was read at the commit shown. Which rules each one contributed to, and what was left out, is listed in `docs/review/SOURCES.md` of the NetAgents repository.

### Addy Osmani, `code-review-and-quality`

- Files: [skills/code-review-and-quality/SKILL.md](https://github.com/addyosmani/agent-skills/blob/57d90c8b288b6d87787e6451f24af6e095ef4488/skills/code-review-and-quality/SKILL.md)
- Commit: `57d90c8b288b6d87787e6451f24af6e095ef4488` of `addyosmani/agent-skills`, 2026-12-03
- Licence: MIT. Copyright (c) 2025 Addy Osmani

### Trail of Bits, `differential-review`

- Files: [SKILL.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/SKILL.md), [methodology.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/methodology.md), [reporting.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/reporting.md), [patterns.md](https://github.com/trailofbits/skills/blob/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review/skills/differential-review/patterns.md). `adversarial.md` was read; nothing was taken from it.
- Commit: `c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5` of `trailofbits/skills`, 2026-12-10
- Licence: CC BY-SA 4.0. See Share-alike below.

### Sentry, `code-review` and `find-bugs`

- Files: [skills/code-review/SKILL.md](https://github.com/getsentry/skills/blob/c6bfe453920f579a497019f3b03e8adbf182c32d/skills/code-review/SKILL.md), [skills/find-bugs/SKILL.md](https://github.com/getsentry/skills/blob/c6bfe453920f579a497019f3b03e8adbf182c32d/skills/find-bugs/SKILL.md)
- Commit: `c6bfe453920f579a497019f3b03e8adbf182c32d` of `getsentry/skills`, 2026-12-11
- Licence: Apache-2.0, read from the repository's `LICENSE`. Copyright 2025 Functional Software, Inc. dba Sentry. The repository has no `NOTICE` file.

### github/awesome-copilot, generic code review instructions

- Files: [instructions/code-review-generic.instructions.md](https://github.com/github/awesome-copilot/blob/fb98e998b20657015b60e633b6102c16ec2ff4a4/instructions/code-review-generic.instructions.md)
- Commit: `fb98e998b20657015b60e633b6102c16ec2ff4a4` of `github/awesome-copilot`, 2026-12-16
- Licence: MIT. Copyright GitHub, Inc.

### Pustelto, `code-review`

- Files: [code-review/SKILL.md](https://github.com/Pustelto/code-review-skills/blob/0ed7268f8134e81ab212c15790f437bf94a4d512/code-review/SKILL.md)
- Commit: `0ed7268f8134e81ab212c15790f437bf94a4d512` of `Pustelto/code-review-skills`, 2026-08-28
- Licence: MIT. Copyright (c) 2026 Tomas Pustelnik

### EveryInc, `compound-engineering-plugin` reviewer personas

- Files: [correctness-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/correctness-reviewer.md), [api-contract-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/api-contract-reviewer.md), [adversarial-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/adversarial-reviewer.md), [maintainability-reviewer.md](https://github.com/EveryInc/compound-engineering-plugin/blob/6ac8fc35e542f97f803031191513d17d99ba4999/skills/ce-code-review/references/personas/maintainability-reviewer.md). The skill's `SKILL.md` and `persona-catalog.md` were read; nothing was taken from them.
- Commit: `6ac8fc35e542f97f803031191513d17d99ba4999` of `EveryInc/compound-engineering-plugin`, 2026-12-15
- Licence: MIT. Copyright (c) 2025 Every

### BMAD-METHOD, `bmad-review` edge-case lens

- Files: [skills/core-tools/bmad-review/references/lens-edge-case-hunter.md](https://github.com/bmad-code-org/BMAD-METHOD/blob/466d3822ba28eeff215d08a52500b2aa4df06cf3/skills/core-tools/bmad-review/references/lens-edge-case-hunter.md)
- Commit: `466d3822ba28eeff215d08a52500b2aa4df06cf3` of `bmad-code-org/BMAD-METHOD`, 2026-12-13
- Licence: MIT. Copyright (c) 2025 BMad Code, LLC. The project's names are its trademarks and appear here only to identify the source.

### OpenAI Codex, review rubric

- Files: [codex-rs/prompts/templates/review/rubric.md](https://github.com/openai/codex/blob/3450932d3b438ef23ca8e499598d288d3035da21/codex-rs/prompts/templates/review/rubric.md)
- Commit: `3450932d3b438ef23ca8e499598d288d3035da21` of `openai/codex`, 2026-12-16
- Licence: Apache-2.0. `NOTICE`: OpenAI Codex, Copyright 2025 OpenAI

### Cursor, `blast-radius`

- Files: [pstack/skills/blast-radius/SKILL.md](https://github.com/cursor/plugins/blob/65f7ce609b20660d4aee5dd5bd748df433459a0c/pstack/skills/blast-radius/SKILL.md)
- Commit: `65f7ce609b20660d4aee5dd5bd748df433459a0c` of `cursor/plugins`, 2026-12-16
- Licence: MIT, for the `pstack` directory that holds the file (`pstack/LICENSE` and `pstack/plugin.json`). Copyright (c) 2026 Lauren Tan. The repository root has no licence file; its README states MIT.

### mgreiler, `code-review-checklist`

- Files: [README.md](https://github.com/mgreiler/code-review-checklist/blob/35875e6383061cc83bccace1884c7dbce1262700/README.md)
- Commit: `35875e6383061cc83bccace1884c7dbce1262700` of `mgreiler/code-review-checklist`, 2026-07-29
- Licence: MIT. Copyright (c) 2020 Michaela Greiler

### Google, eng-practices

- Files: [review/reviewer/looking-for.md](https://github.com/google/eng-practices/blob/3bb3ec25b3b0199f4940b1aa75f0ac5c5753301c/review/reviewer/looking-for.md)
- Commit: `3bb3ec25b3b0199f4940b1aa75f0ac5c5753301c` of `google/eng-practices`, 2024-09-19. The repository is archived and read-only.
- Licence: CC BY 3.0, read from the repository's `LICENSE` and `README.md`.

### curl, `docs/CODE_REVIEW.md`

- Files: [docs/CODE_REVIEW.md](https://github.com/curl/curl/blob/88ce45a1a0ee016f8e236ce3a408f842b0056ab7/docs/CODE_REVIEW.md)
- Commit: `88ce45a1a0ee016f8e236ce3a408f842b0056ab7` of `curl/curl`, 2026-12-15
- Licence: the curl licence (SPDX `curl`), which permits use, copying, modification and distribution provided its notice is kept. Copyright (c) 1996 - 2026, Daniel Stenberg, and many contributors.

### alirezarezvani/claude-skills, `pr-review-expert`

- Files: [engineering/skills/pr-review-expert/SKILL.md](https://github.com/alirezarezvani/claude-skills/blob/40b19f35dbeb989f87fae219f700cbc7af635a61/engineering/skills/pr-review-expert/SKILL.md)
- Commit: `40b19f35dbeb989f87fae219f700cbc7af635a61` of `alirezarezvani/claude-skills`, 2026-12-03
- Licence: MIT. Copyright (c) 2025 Alireza Rezvani

### Microsoft, code-with-engineering-playbook

- Files: [docs/code-reviews/process-guidance/reviewer-guidance.md](https://github.com/microsoft/code-with-engineering-playbook/blob/0bf3f2ca72e4524238958a0c325bb4170642acad/docs/code-reviews/process-guidance/reviewer-guidance.md)
- Commit: `0bf3f2ca72e4524238958a0c325bb4170642acad` of `microsoft/code-with-engineering-playbook`, 2026-12-02
- Licence: CC BY 4.0 for the documentation. Copyright (c) Microsoft Corporation

## Share-alike

"Differential Review" by Omar Inuwa, [Trail of Bits](https://www.trailofbits.com/), from [`plugins/differential-review`](https://github.com/trailofbits/skills/tree/c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5/plugins/differential-review) of `trailofbits/skills` at commit `c8b882174a4a67ef0ff56ea9eb1f02fd62e764e5`, licensed [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The marked rules are adaptations of it and are licensed CC BY-SA 4.0. Trail of Bits does not endorse this adaptation.

## MIT

The MIT-licensed sources above are used under this notice, with the copyright lines given in their entries:

> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Apache-2.0

The Sentry skills (Copyright 2025 Functional Software, Inc. dba Sentry) and the OpenAI Codex rubric (OpenAI Codex, Copyright 2025 OpenAI) are licensed under the Apache License, Version 2.0. You may obtain a copy of the licence at <http://www.apache.org/licenses/LICENSE-2.0>. The text taken from them was modified: selected, reworded and shortened.

## Creative Commons

- "Differential Review" by Omar Inuwa, [Trail of Bits](https://www.trailofbits.com/), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/), modified. The full attribution is under Share-alike above.
- "Google Engineering Practices Documentation" by Google, [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/), modified: a few sentences were reworded and shortened.
- "Code With Engineering Playbook" by Microsoft Corporation, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), modified: a few sentences were reworded and shortened.

## curl

> Copyright (c) 1996 - 2026, Daniel Stenberg, <daniel@haxx.se>, and many contributors, see the THANKS file.
>
> All rights reserved.
>
> Permission to use, copy, modify, and distribute this software for any purpose with or without fee is hereby granted, provided that the above copyright notice and this permission notice appear in all copies.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF THIRD PARTY RIGHTS. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
>
> Except as contained in this notice, the name of a copyright holder shall not be used in advertising or otherwise to promote the sale, use or other dealings in this Software without prior written authorization of the copyright holder.
