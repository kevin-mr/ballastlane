# AI-assisted development evidence

## Purpose

Demonstrate human-directed engineering: planning, prompt design, implementation, validation, correction and improvement. The engineer owns the final decisions. Record representative interactions, not full chat dumps or secrets.

## Tools and workflow

The coding agent is OpenAI Codex in the desktop app. The exact agent version was not recorded. The workflow in AGENTS.md covers context, objective, constraints, acceptance criteria, plan, tests, implementation, review and verified results.

## Evidence template (complete during each slice)

- Slice / requirement IDs:
- Tool and version (if known):
- Actual prompt or representative excerpt:
- AI proposal / code excerpt or commit reference:
- Human review and decision:
- Issues discovered and corrections (if any):
- Edge cases, security and architectural checks:
- Commands executed and actual results (red/green where applicable):
- Remaining risks / limitations:
- Commit reference and review status:

## Initial planning prompt

Read AGENTS.md and the three baseline documents in docs/. Inspect the repository and installed tooling. Plan S0 only. Identify compatible SDK/Angular/Node versions, project references, shared SQLite path, migration ownership and local configuration. List proposed files and verification commands. Do not implement or change files until the plan is approved. Report uncertainties rather than inventing repository state.

## S0 Foundation · December 1, 2026

The user requested a read-only assessment and instructed Codex to “Wait for my approval before executing S0.” Codex read the baseline, checked the tools, confirmed Angular 22 compatibility with the installed Node version, and proposed the S0 scope and acceptance checks. The user installed .NET 10 and subsequently approved the plan. The user asked Codex to “document actual AI contributions, issues, corrections and verification results” and reserved implementation acceptance for review.

Codex created the solution and project references, two MVC hosts, the shared EF Core SQLite configuration, the xUnit checks, a standalone Angular shell with Tailwind, the npm lockfile, and local setup instructions. Domain has no project or package references. Both API hosts use one persistence registration and validate the absolute SQLite path at startup. Integration tests open the native provider from different content roots. Infrastructure owns future migrations, to be applied explicitly using Auth.Api as the EF startup project. Development CORS is limited to the Angular origin. Both hosts use the same configured JWT issuer and audience. Signing keys will be provided locally in S1.

### Issues and corrections

- Codex found the user-installed SDK at `/usr/local/share/dotnet/dotnet`. The shell lacked it on `PATH`, and the sandbox blocked first-run writes under the user profile. Verification used a process-local `PATH` and temporary CLI and package caches.
- The sandbox blocked npm and NuGet DNS and denied MSBuild’s local sockets. The authorized retries restored dependencies and ran the tests and loopback smoke checks.
- The first test build failed with CS0718 because Codex had used static `Program` classes as `WebApplicationFactory<T>` type arguments. Codex made the classes non-static, retaining static entry points. The corrected tests then ran against the empty hosts and reproduced the intended failures.
- The first post-implementation test run passed three cases and failed a path comparison. SQLite canonicalizes macOS’s `/var` alias to `/private/var`. Codex updated the test to assert the configured path on each connection before opening, compare the two absolute paths reported by SQLite, and confirm the requested file exists.

### Executed verification

| Check | Observed result |
| --- | --- |
| `dotnet --info`, `dotnet restore --disable-parallel` | Arm64 SDK 10.0.404 and ASP.NET Core runtime 10.0.15. All seven projects restored. |
| `dotnet test tests/Api.Tests --no-restore` before host implementation | Three cases failed. The health endpoint returned 404 and the two invalid-path cases started without throwing. |
| `dotnet build --no-restore` and `dotnet test --no-build` after corrections | Build had zero warnings and zero errors. Four tests passed with zero failures and zero skips. They exercise both MVC health endpoints, startup validation, the shared file, a literal semicolon in a SQLite path, and foreign-key enforcement. |
| `dotnet run --project … --no-build` and `curl --fail` | Both hosts ran on their documented loopback ports from separate working directories and returned `Healthy`. Both returned the configured CORS origin for an allowed preflight and withheld it for a different origin. |
| `npm install`, cached `npm ci`, `npm ls`, and `npm run build -- --configuration production` | Build passed using Node 26.13.1, npm 11.20.0, Angular CLI 22.3.0, Angular Core 22.3.2, TypeScript 6.0.3, Tailwind and its PostCSS adapter 4.3.5, and PostCSS 8.5.34. The initial install reported zero vulnerabilities. npm warned about native dependency install scripts. The locked install and production build completed. |
| `npm start` and headless Opera | Browser computed the heading’s Tailwind styles as `30px` and weight `700`. No uncaught page exceptions were observed. |
| `dotnet sln list`, `git diff --check`, and file audit | The solution lists all seven projects. The whitespace checks passed for the tracked diff and 38 new files. The reviewed tracked and pending file paths contained no symlinks or generated build outputs. |

S0 covers the foundation. The first migration, Identity and JWT behavior, leave rules, and approval concurrency are scheduled for later slices. Human implementation review is pending. No commit was created.
