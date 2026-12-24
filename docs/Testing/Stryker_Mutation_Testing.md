# Mutation testing (Stryker)

## What it is for

A green test run does not say the tests would notice broken code. Stryker checks that: it plants small
changes — `>` becomes `>=`, a statement is dropped, a `return` gives back something else — builds them
into one copy of the project and switches them on one at a time, running the tests that cover the line.

- The tests fail — the mutant is **killed**: the suite pins that behaviour.
- The tests stay green — the mutant **survived**: nothing in the suite depends on that line.

A survivor is a candidate for a new test, not a defect by itself.

## Setup

`dotnet-stryker` is a local tool. After cloning, from the solution root:

```shell
dotnet tool restore
```

`stryker-config.json` at the solution root holds what every run shares: the calls left out as noise
(see *What is noise*), the extra time for the tests of a mutant (see *Timeout*) and the reports.

## Running it

From the solution root, every project:

```shell
dotnet build/Testing/run-stryker.cs
dotnet build/Testing/report-stryker.cs
dotnet build/Testing/join-stryker-reports.cs
```

Some projects, by folder name, separated by spaces:

```shell
dotnet build/Testing/run-stryker.cs -- DataOrganizer.Hierarchy DataOrganizer.Documents
dotnet build/Testing/report-stryker.cs
dotnet build/Testing/join-stryker-reports.cs
```

`run-stryker.cs` pairs `src/X/X.csproj` with `tests/X.UnitTests` and `tests/X.IntegrationTests`, whichever exist.
It skips a project without a test project, a project with Avalonia views (see below) and
`Setup.CustomActions`: that targets .NET Framework, and its tests compile its files instead of
referencing it, while Stryker mutates only a referenced project.

Only the project's own tests catch its mutants, so the score says how well they pin it. `run-stryker.cs`
starts Stryker from the project folder for that reason: from the solution root Stryker switches to
solution mode and takes every test project that depends on the project, whatever `-tp` says — for
`DataOrganizer.Hierarchy`, minutes instead of seconds.

Stryker runs half as many test sessions as there are logical processors; `--concurrency N` changes that,
and more sessions than processors are not faster (see *Timeout*). A run changes nothing in the
repository.

`report-stryker.cs` prints the scores of the latest run, an interrupted one too, one line per project:

- **Mutants** — every mutant planted, the ignored ones included.
- **Killed**, **Survived**, **NoCoverage**, **Timeout**, **CompileError** — see *Reading the report*.
- **Score** — Stryker's: killed and timed-out mutants against all tested or left without coverage.
- **Without flips** — the same without the flips of `ConfigureAwait` (see *What is noise*); compare
  runs by this one.

Below the table: the methods Stryker dropped in safe mode, and the projects without a report.

## Projects Stryker cannot run

**A project with Avalonia views cannot be mutated.** The Avalonia generator finds the `.axaml` files by per-file
metadata that Stryker does not pass on, so it writes no `InitializeComponent`, and the mutated `DataOrganizer.UI`
fails with CS0103 before the first mutant.

## Methods Stryker drops

A build error that cannot be pinned on one mutant makes Stryker drop every mutant of its method:

    Safe Mode! Stryker will remove all mutations in <Method> and mark them as 'compile error'.

Most often it is CS0165 from a variable declared in a condition, such as `if (… is not { } files)` or
`while (reader.TryRead(out var item))`: a mutant that turns the condition around leaves the variable
unassigned, and the compiler reports the line that uses it. Such mutants count as CompileError and stay
out of the score, so the percentage hides the unchecked method. `report-stryker.cs` lists these methods
after the table; the list depends on the whole set of mutants, so take it from the latest run. A method
under `[ExcludeFromCodeCoverage]` may show up too and needs no check.

Check a dropped method by hand: copy the file aside, change one line, run the tests, put the file back and compare
it with the copy.

## Reading the report

`join-stryker-reports.cs` joins the reports of the latest run in `StrykerOutput/<time>/mutation-report.html`
(not in git): a tree of projects with their scores, and the source with every mutant on its own line. Here the flips of
`ConfigureAwait` are Ignored, with the reason, so its scores are the *Without flips* column;
`mutation-report.json` next to it is the same for parsing. Each project's own reports, flips included,
lie in `StrykerOutput/<time>/<Project>/reports/`, and what Stryker printed in `output.log` next to that folder.

Statuses, in the order worth looking at:

- **Survived** — the tests did not notice. Start here.
- **NoCoverage** — no test runs that line: a missing test, not a weak one.
- **Killed** — the suite noticed.
- **Timeout** — counted as noticed. Usually the change made a loop endless or left a task waiting. A busy
  processor gives timeouts too: with Stryker's default five extra seconds, parallel sessions timed out
  mutants that pass or fail with fewer sessions. The config gives twenty (`additional-timeout`), and two
  runs then agree mutant by mutant; a mutant that times out only with a high `--concurrency` is still false.
- **Ignored** — noise (see *What is noise*), or covered by a mutant that removes the whole block; the
  report gives the reason.
- **CompileError** — the mutant did not build, or its method was dropped (see *Methods Stryker drops*).

The percentage is not a target: walk the survivors once and decide for each whether a test is worth it.

## What is noise

Not every survivor can be killed:

- **Equivalent mutants** — the change cannot alter the result: `digits >= count` and `digits > count`
  behave the same when the equal case gives the same value in both branches.
- **What we do not test on purpose** — logging and notifications, the wording of messages, diagnostic
  dumps of properties, code on the real file system or the operating system, thin wrappers over EF Core,
  and data lists where a test per entry would only copy the list.
- **`ConfigureAwait(false)` turned into `(true)`** — invisible to any test. `ignore-methods` would drop the
  whole call chain ending in `ConfigureAwait`, together with the removal of the awaited call and the
  mutants in its arguments, so the flips stay in the report as survivors; *Without flips* leaves them out.

Noise is marked where it lives, so a moved or renamed member keeps its mark:

- **A type, a method or a property** gets the attribute with the reason; Stryker and coverage tools skip it:

      [ExcludeFromCodeCoverage(Justification = "Only writes to the log")]

- **A field or a single statement** gets a Stryker comment with the reason, on a line of its own. `once`
  covers the next statement, or a `catch` with its body, so a comment above an `if` also covers the removal
  of its block; a field sits between `disable all` and `restore all`:

      // Stryker disable once Statement : only writes to the log
      // Stryker disable all : a list of words; a test per entry would copy it
      // Stryker restore all

- **A call the whole solution makes by one convention** stays in `ignore-methods`, as marking it would take
  a comment at every call: the calls on `_logger`; `.LogWarning` and `.LogException` (Stryker sees only the
  name after `?.`); `Trace.WriteLine`; exception messages (`*Exception.ctor`; the `throw` is still mutated);
  the calls on `_notification` and on the failure reporters (`_failureReporter`, `_dbFailureReporter`,
  `_encryptionFailureReporter`); the registrations of services (`services.Add*`), as the tests of the
  application check the whole container; and `ArgumentNullException.ThrowIfNull`, as a non-nullable
  parameter gets `null` only through `null!`. The guard test `StrykerIgnoreMethodsConsistencyTests` fails
  when a pattern no longer matches any call.

The calls on `_notification` include those of `DbFailureReporter` and `EncryptionFailureReporter`, whose
notification is their contract: their own tests check it, Stryker does not.

A mark covers every mutant of its kind in the statement, so it is not set where a killed mutant of the same
kind sits next to an equivalent one; that equivalent mutant stays a survivor. When the only statement of a
block is marked, Stryker removes the whole block instead, so the mark goes above the `if`, `catch` or
`finally` and names `Block` too.

A left-out call takes its arguments with it, so `ignore-methods` names no call whose arguments do real work:
`LogSnackbar(text, level, Show(...))` would hide the showing of the message. Nor a pattern like `*Log*`,
which also takes in `Math.Log2` or `LogCallback`.

String literals are mutated too: in the layer projects a literal is often logic — a line break, a marker, a
language id. A literal that is only wording, such as a question to the user, survives as noise.

## Keeping the suite fast

Stryker runs the covering tests for each mutant, so a slow test makes a slow run. `dotnet test` prints the
time per assembly — the cheapest check:

```shell
dotnet test DataOrganizerApp.slnx --no-build --nologo
```

For per-test times, run with the trx logger and open the file in Visual Studio, where Test Explorer sorts by
duration:

```shell
dotnet test DataOrganizerApp.slnx --no-build --logger trx
```
