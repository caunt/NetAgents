<!-- netagents-pack begin csharp -->
## C# builds

The C# projects build with the `NetAgents.Analyzers` rules. Every build formats their sources, applies the automatic fixes, names each file it rewrote, and fails on any rule violation left. Commit what a build rewrites apart from your own changes. Never bypass a rule: no `#pragma warning disable`, `[SuppressMessage]` or `NoWarn` for it, no lowered severity in `.editorconfig` or `.globalconfig`, no weakened project setting and no removed package reference. Change the code instead, and where that would change behaviour or a public API, ask your person first.
<!-- netagents-pack end csharp -->
