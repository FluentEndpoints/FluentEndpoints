# FluentEndpoints

## Product

A .NET 11 library for ASP.NET Core: one class per endpoint (`IEndpoint` with a static `Map` and an instance `Handle`), mapped by a Roslyn source generator that replaces RequestDelegateFactory, so under NativeAOT a request meets reflection only where dependency injection calls the endpoint's constructor. Validation runs inside the generated request delegate. Two packages: `FluentEndpoints` and `FluentEndpoints.Validation`. The first release is 0.1.0.

## Layout

- `src/FluentEndpoints`: the public API (`IEndpoint`, `IEndpointBuilder`, `AddValidation<T>()`, options) and the runtime helpers in `FluentEndpoints.Generated` that generated code calls. Those helpers are public API too.
- `src/FluentEndpoints.Generators`: the generator, the analyzers (FE0001–FE0016) and the suppressor; netstandard2.0, Roslyn 5.12.0. `src/FluentEndpoints.Generators.CodeFixes`: code fixes.
- `src/FluentEndpoints.Validation`, `src/FluentEndpoints.Validation.Analyzers` (FE1001–FE1006) and
  `src/FluentEndpoints.Validation.Analyzers.CodeFixes` (the FE1002 code fix): the fluent validation library, which knows
  nothing about HTTP. It has no package dependency: it uses the BCL and `Microsoft.Extensions.DependencyInjection.Abstractions`, both in the shared framework. `FluentEndpoints` does not reference it; generated code bridges the two, so the validation members that generated code calls are helper contract too.
- `tests/`: `FluentEndpoints.Tests` (runtime, parity with RequestDelegateFactory), `FluentEndpoints.Generators.Tests`, `Sample.Tests` (the Aspire tests of the sample), `FluentEndpoints.Validation.Tests`, `FluentEndpoints.Validation.Analyzers.Tests`, and `FluentEndpoints.Aot.TestApp`, the NativeAOT test app with `smoke.sh`.
- `benchmarks/`: request, generator and validation scenarios, and `FluentEndpoints.Benchmarks.Runner`, the interleaved A/B runner.
- `samples/`: `Sample.AppHost`, `Sample.HttpService` and `Sample.ServiceDefaults`, an Aspire sample whose endpoint shows validation; `tests/Sample.Tests` runs it.
- `docs/guide/`: the user guide, one page per topic. The guide and the XML docs of the public API are the authority on behaviour, and the tests prove it: a behaviour a user can rely on is stated there, and a change that makes guide or XML doc text false updates that text in the same commit. Behaviour matches minimal APIs except where `docs/guide/requests-and-responses.md` (Differences from minimal APIs) and `docs/guide/openapi.md` say otherwise. `docs/release.md`: the release procedure and the compatibility and packaging rules a release keeps.

## Commands

- Build: `dotnet build FluentEndpoints.slnx -c Release -warnaserror`.
- Tests, one project: `dotnet test --project tests/<Project>`, focused with `-- --filter-method "*<Name>"`. All five test projects must pass before a commit.
- A/B: `dotnet run -c Release --project benchmarks/FluentEndpoints.Benchmarks.Runner -- <benchmark project> --baseline <ref> [--rounds <n>] [-- --filter "<regex>"]`, on an idle machine.
- NativeAOT check (Docker, from Git Bash with `MSYS_NO_PATHCONV=1`), on a fresh `git clone` of the commit under test, since a copy of the live tree picks up locked `.vs` files and uncommitted edits:

  ```bash
  docker run --rm -v "<clone>:/repo:ro" mcr.microsoft.com/dotnet/sdk:11.0 bash -c '
    apt-get update -qq && apt-get install -y -qq clang zlib1g-dev jq > /dev/null
    cp -r /repo /src && cd /src
    dotnet publish tests/FluentEndpoints.Aot.TestApp -c Release -r linux-x64 -o /aot | tee /publish.log
    ! grep "warning IL" /publish.log && bash tests/FluentEndpoints.Aot.TestApp/smoke.sh /aot/FluentEndpoints.Aot.TestApp
    bash eng/package-smoke.sh'
  ```

  Expected: no `warning IL` lines, every smoke check `ok`, and the package smoke passing. An AOT test endpoint whose parameter or result type is new needs that type in `AotJsonContext`, or the OpenAPI document answers 500.

## Conventions

- **Code**: no comments, except XML docs on public API (every public member of both packages; the `FluentEndpoints.Generated` helpers get a one-line summary) and a tool directive that needs a reason. No helper, constant or variable with a single use, unless it is a domain value. Rule message texts are written inline at each rule, even when repeated across receivers; a local whose name is a message placeholder key may have a single use. Lines of at most 120 characters; in a fluent chain of more than two calls, one call per line; long signatures and argument lists one per line; wrapped boolean operators start the line. Tests separate arrange, act and assert with blank lines (xUnit v3, Shouldly). Keep each file's line endings (CRLF except `*.sh`).
- **Direction**: fluent configuration over new attributes; parameter binding keeps the standard ASP.NET attributes. Custom types bind only through `IParsable<T>` and `IBindableFromHttpContext<T>`. Services reach an endpoint through its constructor, never through `Handle`. Endpoints are transient services resolved from dependency injection. Generated code stays visible in the IDE.
- **Generated code** compiles without warnings for every endpoint shape the generator accepts; a shape it cannot generate gets an FE diagnostic instead. Generated files disable only CS0612 and CS0618, so obsolete user code warns in the user's files alone; for user code that does not compile, generated code adds no errors of its own.
- **No workarounds**: a change goes through the documented API of ASP.NET Core, Roslyn or System.Text.Json, used the way its vendor intends: no reflection over private members, no reliance on internals, no `!`, cast or `#pragma` that hides a real mismatch. When the platform cannot do what a task asks, take its own pattern even where it gives less, and record the choice, its cost and the alternatives for the owner.
- **Performance**: a performance change is kept only when an A/B run confirms it; production-shaped scenarios outrank synthetic best cases.
- **Dependencies**: on their latest stable version, except `Microsoft.CodeAnalysis.*`, which stays on the Roslyn of SDK 11.0.1xx.
- **Public API**: every change to it is listed in `PublicAPI.Unshipped.txt`.
- **Documents** written into the repo are in English. Specs, plans, reviews and analyses are working files: they stay under `.superpowers/`, which git ignores, and are never committed.
- **Commits**: plain sentences, no attribution trailers; stage files by explicit path; never push without the owner.

## Claude Code setup

Everything lives in `.claude/` and is checked in.

- **Agents** (`.claude/agents`): `architect` designs and audits structure, `reviewer` checks a diff for defects and slop, `security` audits what a client can do to an application and the release path, `performance` measures time, allocations, JIT and size. The author of a change does not review it. `architect` runs on Fable, `reviewer` and `security` on Opus, `performance` on Sonnet, all at `xhigh` effort.
- **Skills** (`.claude/skills`): `dotnet-inspect` finds evidence about .NET packages and APIs instead of guessing.
- **Settings** (`.claude/settings.json`): no attribution in commits or pull requests; a request waits out an overloaded model or a spent usage window (up to six hours) instead of failing; read-only git and the build and test commands need no approval.
