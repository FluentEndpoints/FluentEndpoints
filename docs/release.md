# Release

Pushing a `v*.*.*` tag runs `.github/workflows/publish.yml`:

1. `verify` runs `build.yml` (build and tests, Native AOT, package smoke).
2. `pack` checks that the tag equals `v` plus the MSBuild `Version`, that no GitHub release exists for the tag, and
   that nuget.org does not serve the version for `FluentEndpoints` or `FluentEndpoints.Validation` yet. Then it packs
   both.
3. `publish` waits for approval of the `nuget` environment. It downloads each package that nuget.org already serves
   at the version and compares its files, without the repository signature `.signature.p7s`, with the package `pack`
   built: a difference fails the job, a match skips the package. Then it pushes the other packages one at a time,
   `FluentEndpoints` first, with a short-lived key from trusted publishing and without `--skip-duplicate`, and then the
   symbol packages of both with `--skip-duplicate`, so a symbol package that nuget.org is still validating is skipped.
4. `release` creates the GitHub release with the packages attached. A tag with a `-`, such as `v0.2.0-rc.1`, creates
   a prerelease. GitHub generates its notes from the pull requests merged since the previous release, grouped by
   label as `.github/release.yml` sets: `breaking-change`, `enhancement`, `bug` and `documentation`, and any other
   label, or none, under Other changes. So every change reaches `main` through a pull request, labelled for its group;
   a commit pushed to `main` directly is missing from the notes.

Running the workflow by hand (`workflow_dispatch`) only runs `verify` and `pack`, so it works as a dry run.

## Prerequisites

One-time setup, before the first tag.

- [ ] GitHub: create the environment `nuget` (Settings > Environments) and add required reviewers. If it is missing,
  GitHub creates it on first use with no protection, and the push happens without approval.
- [ ] GitHub: limit the deployment branches and tags of the `nuget` environment to the release tags. Choose Selected
  branches and tags, click Add deployment branch or tag rule, and add a rule with Ref type Tag and the name pattern
  `v*.*.*`. The nuget.org policy matches the workflow file name and the environment, not the ref, so without this
  rule a `publish.yml` run from any branch gets a key once its deployment is approved.
- [ ] GitHub: add a tag ruleset that targets `v*.*.*` and restricts updates and deletions, so a release tag cannot be
  moved once it started a publish, and one that targets `v*.*.*` and restricts creations, with the maintainers in its
  bypass list, so only they can create a release tag.
- [ ] GitHub: create the label `breaking-change`; `enhancement`, `bug` and `documentation` are GitHub's defaults.
- [ ] GitHub: add the repository secret `NUGET_USER`: the nuget.org username (profile name), not the email address.
- [ ] nuget.org: open the username menu > Trusted Publishing and add a policy:
  - Repository Owner `FluentEndpoints`, Repository `FluentEndpoints`, Workflow File `publish.yml` (file name only),
    Environment `nuget`.
  - `NUGET_USER` holds the username of the account that creates the policy; nuget.org looks the policy up by its
    creator.
  - Select the scopes "publishing new packages" and "publishing new versions of existing packages", with a glob
    pattern that covers `FluentEndpoints` and `FluentEndpoints.Validation`. Neither id exists on nuget.org yet, so the
    first push creates them, which needs the first scope. Every later release needs the second, so without it the
    policy stops working at 0.2.0.
- [ ] GitHub: update branch protection to the current required checks from `build.yml`:
  - `Build & Test (11.0.1xx)`
  - `Native AOT`
  - `Package Smoke (11.0.1xx)`

  These are the names pull-request runs report. Inside the Publish run the same jobs show as `Verify / <name>`.

### Pinned actions

Workflows pin every action to a full commit SHA. This table records the release tag each SHA was resolved from. To
update an action, resolve its new tag with `git ls-remote --tags https://github.com/<owner>/<repo>`, take the peeled
`^{}` commit for an annotated tag, and replace the SHA in every workflow and here.

| Action | Tag | Commit |
| --- | --- | --- |
| `actions/checkout` | `v7.0.1` | `3d3c42e5aac5ba805825da76410c181273ba90b1` |
| `actions/download-artifact` | `v8.0.2` | `9000827ccba6bdab643e8b6fd33ac0654aef8333` |
| `actions/setup-dotnet` | `v6.1.0` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` |
| `actions/upload-artifact` | `v7.0.2` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` |
| `clearlyip/code-coverage-report-action` | `v7.0` | `110af9d4ec87b6706f182fd90e3102af9e5203bf` |
| `danielpalme/ReportGenerator-GitHub-Action` | `v5.6.3` | `fd404d06b34ea07a99ad9bf691bfc0b2cb9fcdb4` |
| `dorny/test-reporter` | `v3.3.1` | `cfe4f467e06cc05e761e95598cef167f4cdde525` |
| `NuGet/login` | `v1.2.0` | `8d196754b4036150537f80ac539e15c2f1028841` |
| `softprops/action-gh-release` | `v3.0.5` | `88b783939ccdbabad21b9a37510aed7fad5f2e60` |

## Pre-tag checklist

- [ ] The remaining robustness, performance and documentation work for 0.1.0 is merged, and the README is rewritten.
- [ ] Analyzer rules are moved from `AnalyzerReleases.Unshipped.md` to `AnalyzerReleases.Shipped.md` in both
  `src/FluentEndpoints.Generators` and `src/FluentEndpoints.Validation.Analyzers`.
- [ ] The public shapes that freeze when `PublicAPI.Unshipped.txt` moves to `PublicAPI.Shipped.txt` are reviewed:
  - the positional parameter names of the Validation metadata records (`FormatMetadata`, `LengthMetadata`,
    `PatternMetadata`, `RangeMetadata` and the rest);
  - `RequestBinder.Required<T>`, the one remaining `Required` helper;
  - `FluentEndpoints.Validation.ValidationLimits` and its `init` properties;
  - the error codes and message keys of the built-in rules, which [Compatibility](#compatibility) makes public API.
- [ ] The entries of `PublicAPI.Unshipped.txt` are moved to `PublicAPI.Shipped.txt` in both `src/FluentEndpoints` and
  `src/FluentEndpoints.Validation`.
- [ ] Run `publish.yml` by hand from the release commit and check that `verify` and `pack` pass.
- [ ] The remote holds no branch other than `main` when the repository becomes public.
- [ ] The repository is public, so the README links and the rule help links resolve.
- [ ] `Version` in `Directory.Build.props` is `0.1.0`.
- [ ] The 0.1.0 release notes are written.

## Release

- [ ] Tag the release commit on `main` and push the tag:

  ```
  git tag v0.1.0
  git push origin v0.1.0
  ```

- [ ] Approve the `nuget` environment when `publish` waits for review.
- [ ] Check the GitHub release and both packages on nuget.org.
- [ ] At 0.1.0 only: replace the generated notes with the hand-written ones:
  `gh release edit v0.1.0 --notes-file <file>`.

### Recovery

A failed publish or release is finished from the same run where it can be, without a push by hand.

- If `publish` or `release` fails, open the run and choose Re-run jobs > Re-run failed jobs, within 30 days of the
  run and while its `packages` artifact exists. `pack` does not run again: the re-run uses its `packages` artifact
  and its version. `publish` skips each package that nuget.org already serves with the same files, pushes the others
  and pushes both symbol packages again; `release` then creates the release. GitHub documents that an approval given
  in the run passes again in a re-run of failed jobs; if it asks again, approve it.
- If the re-run fails with a 409 for a package that nuget.org does not list yet, nuget.org is most likely still
  validating the first push. Wait until nuget.org lists the version, usually within 15 minutes, and re-run failed
  jobs again. If it still fails after an hour, read the 409 message: a version nuget.org will not take cannot be
  finished; handle it like a rejected package.
- If `publish` reports that nuget.org has a different package, or nuget.org rejects a package (400), the version
  cannot be finished: unlist what it published on nuget.org, raise `Version` and release under a new tag.
- If `release` created the release without every package, delete it with `gh release delete <tag>`, which keeps the
  tag, and re-run failed jobs.
- Do not use Re-run all jobs: it runs `pack` again, which fails once nuget.org lists either package. Never delete,
  move or re-push a release tag once `publish` has started.

## Post-release

- [ ] At the first 1.0.0 release only: record the package-validation baseline (`EnablePackageValidation`,
  `PackageValidationBaselineVersion`).

## Compatibility

Every release keeps these rules.

- From 1.0.0 the public API of both packages, the `FluentEndpoints.Generated` helpers included, is add-only, so code
  generated against one version runs on later ones. Before 1.0.0 a minor version may change it.
- Before 1.0.0, a release that breaks the contract between generated code and the runtime adds a new
  `EndpointBuilder.Map` overload for newly generated code and keeps the old one as a stub that throws
  `InvalidOperationException` naming the assembly to rebuild. A module compiled against the old contract then fails at
  startup instead of answering 500 on its first request.
- Both packages ship together under one version, and an application that references both keeps them at the same
  version. Generated code calls both, and the stub cannot catch a skew between them, because neither package depends
  on the other.
- The generated `AddFluentEndpoints()` registers the services the runtime needs by calling `RuntimeServices.Add`, so a
  newer runtime can register more without recompiling the projects that use it.
- Generated code also calls `FluentEndpoints.Validation`, which `FluentEndpoints` does not reference. A release keeps
  these members as it keeps the helpers: `ValidatorServiceCollectionExtensions.AddValidator<T, TValidator>()`,
  `Validator<T>` and its `ValidateAsync(instance, services, limits, cancellationToken)`, `IValidator<T>`,
  `ValidationLimits`, its parameterless constructor and its `init` properties, `ValidationResult.IsValid` and
  `Errors`, and `ValidationError` with `Path`, `Message` and `ErrorCode`.
- An interface that applications implement (`IEndpoint`, `IValidator<T>`, `IValidationMessageProvider`,
  `IRuleMetadata`) never gains a member; a new capability comes as a new interface.
- The error codes and message keys of the built-in rules, listed in
  [Messages and translations](guide/validation.md#messages-and-translations), are public API: renaming one breaks
  every translation that uses it. The selector forms take their keys from locals that the PublicAPI files do not
  track; the provider theory in `MessageProviderTests` guards them.

## Packaging

- Two packages ship, `FluentEndpoints` and `FluentEndpoints.Validation`, each with its symbols as a `.snupkg`. The
  generator, analyzer and code-fix projects are not packed on their own: `FluentEndpoints` carries the generator and
  its code fixes, `FluentEndpoints.Validation` its analyzers and their code fix.
- The analyzers of both packages are built on Roslyn 5.12.0 and go under `analyzers/dotnet/roslyn5.12/cs`, so the SDK
  resolves them only for a compiler of Roslyn 5.12 or later, and an older compiler does not load them and reports no
  CS9057. The packages do not check the compiler: a project that uses `FluentEndpoints` then fails with CS1061 on
  `AddFluentEndpoints` and `MapFluentEndpoints`; one that uses only `FluentEndpoints.Validation` builds without its
  analyzers.
- `FluentEndpoints` has `buildTransitive/FluentEndpoints.targets` and no `build/` folder, because NuGet ignores
  `build/` when `buildTransitive/` exists.
- NuGet hands a package's analyzers to every project that references it, also through a `ProjectReference`, and
  neither a `PrivateAssets` other than `all` on the package reference (`all` drops the whole package) nor a
  dependency's `exclude` keeps them out. The targets file therefore removes the analyzers of `FluentEndpoints` unless
  the project references the package directly with a `PackageReference`; `EnableFluentEndpointsGenerator` set to
  `true` keeps them and `false` removes them.
- `FluentEndpoints` depends on `Microsoft.AspNetCore.OpenApi` for the OpenAPI 400 transformer.
  `FluentEndpoints.Validation` has no package dependency.
- Both packages carry the repository's `README.md`, so its links are absolute `https://` links or `#` anchors:
  nuget.org resolves no relative link.
- `eng/package-smoke.sh` checks the packages and their symbols, the folders, the README and its links, and which
  projects run the generator. It checks neither the dependencies nor an older compiler.
