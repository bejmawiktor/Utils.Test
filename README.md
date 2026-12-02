# Utils.Test

Test helpers for suites built on [Utils](../Utils), published as a single
`Utils.Test` package to the private GitHub feed. The scope is deliberately
narrow: **TUnit and `Utils`, nothing else.** A unit test project that references
this package must not gain a dependency on a database driver, a broker or
ASP.NET Core — that isolation is what keeps the inner loop fast.

- **Target framework:** `net10.0`
- **Dependencies:** `Utils`, `TUnit.Core`

## What goes in here

Candidates extracted from the service suites, where each of them exists in three
near-identical copies today:

| Area | Namespace | What it gives you |
| --- | --- | --- |
| **TestData** | `Utils.Test.TestData` | `TestCase.Of<T>(data, name)`, `ExpectedErrors.Of(params IError[])`, `ValueValidationErrorPair<T>` and its `ToTestDataRows(...)` projection. |
| **Functional** | `Utils.Test.Functional` | Assertions and deconstruction helpers over `Result<,>` / `Result<>`. |
| **Validation** | `Utils.Test.Validation` | Assertions over `ValidationResult<IError>` and named-rule validators. |

Anything that needs a container, a broker, a message bus or ASP.NET Core belongs
in a `DDD.Test.*` package instead, not here.

## Layout

```
Utils.Test/
  Directory.Build.props        TargetFramework, LangVersion, Nullable, XML docs
  Directory.Packages.props     central package management
  nuget.config                 the private GitHub feed
  dotnet-tools.json            CSharpier
  Utils.Test.sln
  src/Utils.Test/
  tests/Utils.Test.Tests.Unit/
```

## Building & testing

```bash
# build
dotnet build Utils.Test.sln

# unit tests (TUnit ships its own runner, so the suite runs as a program)
dotnet run --project tests/Utils.Test.Tests.Unit

# formatting
csharpier format .
```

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

The test project doubles as living documentation: its `TestDoubles` folder holds
complete, working implementations rather than mocks.
