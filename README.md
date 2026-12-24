# ✨ NetAgents

[![NuGet](https://img.shields.io/nuget/v/NetAgents.Analyzers.svg)](https://www.nuget.org/packages/NetAgents.Analyzers)

**Code review rules for agent-powered repositories, and C# standards enforced on every build.**

## 🚀 Review rules

Tell your agent, in the repository you want the rules in:

> Clone https://github.com/caunt/NetAgents into a temporary folder outside this repository, then read INSTALL.md from that clone and follow it.

It adds [`REVIEW.md`](REVIEW.md), the rules an agent follows when you ask it to review a change, and, where you have none of your own, [`CONTRIBUTING.md`](CONTRIBUTING.md) and a [pull request template](.github/PULL_REQUEST_TEMPLATE.md). It commits on the branch you are on, pushes nothing, and keeps the text of any `REVIEW.md` you already have. In a repository with C# projects it also adds the package below, unless the repository already uses it.

## 📦 C# package

```bash
dotnet add package NetAgents.Analyzers
```

`NetAgents.Analyzers` formats your sources and applies code fixes on every build, then reports the remaining violations as build errors. It requires the latest major .NET SDK. See [what builds do](src/Packaging/README.md) and [every rule it enforces](docs/engineering-rules.md).

## 📄 License

[MIT](LICENSE), except the review rules marked †, which are licensed CC BY-SA 4.0: see the notices at the end of [REVIEW.md](REVIEW.md).
