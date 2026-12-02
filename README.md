# Utils.Test

Test helpers for suites built on [Utils](../Utils), published to the private GitHub
feed. Like `DDD.Test`, the repository holds several packages that ship
independently: the core package is **TUnit and `Utils`, nothing else**, so a unit
test project that references it gains no database driver, broker or ASP.NET Core —
that isolation is what keeps the inner loop fast. Infrastructure helpers live in
satellite packages next to it.

Everything here is independent of `DDD`. Helpers that need a `DDD` type — event
dispatchers, DTO repositories, transactional event scopes — belong in `DDD.Test`,
which sits on top of this repository the way `DDD` sits on `Utils`.

- **Target framework:** `net10.0`

## Packages

| Package | Depends on | What it gives you |
| --- | --- | --- |
| **Utils.Test** | `Utils`, TUnit | `TestCase.Of<T>(data, name)`, `ExpectedErrors.Of(params IError[])`, `ValueValidationErrorPair<T>` and its `ToTestDataRows(...)` projection; `InMemoryAsyncUnitOfWorkFactory<TUnitOfWork>` for handing an application service its unit of work. |
| **Utils.Test.AspNetCore** | ASP.NET Core | `TestAuthenticationHandler` (bearer token as the acting user), `ProblemDetails` extension-member readers. |
| **Utils.Test.Persistence.Postgres** | Testcontainers, Npgsql, EF Core | a Postgres test database: container with the data directory in memory, a template built once and cloned per test, connection-string building, pool clearing; `TestDbContextFactory<TContext>`. |
| **Utils.Test.Messaging.Kafka** | Confluent.Kafka, Wolverine | the snapshot stack (`SnapshotsContainer`, `SnapshotsPublisher` and their builders, `PublishedSnapshot`). |

Adding another one is a new project under `src/`, a `PackageVersion` entry and one
more `Pack` step in `.github/workflows/deploy-nuget.yml`.

## Layout

```
Utils.Test/
  Directory.Build.props        TargetFramework, LangVersion, Nullable, XML docs
  Directory.Packages.props     central package management
  nuget.config                 the private GitHub feed
  dotnet-tools.json            CSharpier
  Utils.Test.slnx
  src/Utils.Test/                            TestData/, Persistence/
  src/Utils.Test.AspNetCore/
  src/Utils.Test.Messaging.Kafka/
  src/Utils.Test.Persistence.Postgres/
  tests/Utils.Test.Tests.Unit/               one folder per module
```

## Building & testing

```bash
# build
dotnet build Utils.Test.slnx

# unit tests (TUnit ships its own runner, so the suite runs as a program)
dotnet run --project tests/Utils.Test.Tests.Unit

# formatting
csharpier format .
```

The unit suite never starts a container or a broker: container start-up, template
cloning and reading a live topic are exercised by the services' integration suites,
which have both to run against.

## Test conventions

The suite follows the library convention, which differs from the one the
services use:

- one test class per type under test, named `{Type}Test`, `internal` by default
- test methods are `Test{Member}_When{Condition}_Then{Expectation}`
- `[NotInParallel]` on any class touching static or ambient state
- hand-written doubles in `TestDoubles/`, suffixed `Fake` or `Stub`; Moq only
  where an interface needs a one-off stub
- `_ = await Assert.That(x).IsEqualTo(y);` — awaited, result discarded
- the folder layout under `tests/` mirrors the module folders under `src/`
- lifecycle hooks are written `[Before(HookType.Test)]` / `[After(HookType.Test)]`
  rather than `[Before(Test)]`: inside this assembly the bare `Test` binds to the
  `Utils.Test` namespace, not to TUnit's hook type

The test project doubles as living documentation: its `TestDoubles` folder holds
complete, working implementations rather than mocks.
