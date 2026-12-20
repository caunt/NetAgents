# ✨ NetAgents

[![NuGet](https://img.shields.io/nuget/v/NetAgents.Analyzers.svg)](https://www.nuget.org/packages/NetAgents.Analyzers)

**Shared rules for agent-powered repositories, in any language.**

NetAgents is a rule pack your coding agent installs into a repository: rules for working (a review by a fresh agent before every push, no weakening of what the repository enforces unless you ask, and a commit format where the repository has none) and rules for reviewing code (`REVIEW.md`, with the repository's own rules on top). Where the repository has C# projects, it also adds the `NetAgents.Analyzers` package to every one of them, which formats the code and enforces its coding standards on every build.

## 🚀 Install the rule pack

Tell your agent, in the repository you want the rules in:

> Clone https://github.com/caunt/NetAgents into a temporary folder outside this repository, then read INSTALL.md from that clone and follow it.

The agent works on a new branch and pushes nothing. It drafts the repository's own review rules and shows them to you, and it ends by reporting every file it changed, the commit of the pack it installed, and anything it could not do. [INSTALL.md](INSTALL.md) is what it follows; following it again updates the pack's text and leaves the repository's own rules alone.

What it installs:

- `REVIEW.md`: the code review rules, with a "Repository rules" section the agent writes for your repository;
- `AGENTS.md`: the working rules and a copy of the review rules, added to the guidance the repository already has, which wins where the two disagree;
- `CLAUDE.md` and `GEMINI.md`: one line each that makes those agents read `AGENTS.md`;
- `REVIEW-NOTICE.md`: the notices the rules' sources require. The rules marked † are licensed CC BY-SA 4.0;
- for C#: a reference to `NetAgents.Analyzers` in `Directory.Build.props`, or in `Directory.Packages.props` where versions are managed centrally.

This repository uses exactly the rules it installs: its own [`REVIEW.md`](REVIEW.md), [`AGENTS.md`](AGENTS.md), [`REVIEW-NOTICE.md`](REVIEW-NOTICE.md), [`CLAUDE.md`](CLAUDE.md) and [`GEMINI.md`](GEMINI.md) are the text the pack hands out.

## 📦 The C# package

**Consistent C# standards, enforced on every build.** `NetAgents.Analyzers` formats your sources and applies available code fixes when you build, then reports the remaining violations as build errors.

```bash
dotnet add package NetAgents.Analyzers
```

It requires the latest major .NET SDK. [The package's README](src/Packaging/README.md) explains what builds do and every formatting rule, and [the engineering rules](docs/engineering-rules.md) list every rule it enforces.

The README packed with the package, shown on nuget.org, is `src/Packaging/README.md`: it describes only the package and points here for the rule pack.

## 📄 License

[MIT](LICENSE), except the review rules marked †, which are licensed CC BY-SA 4.0: see [REVIEW-NOTICE.md](REVIEW-NOTICE.md).
