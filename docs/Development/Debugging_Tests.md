# Debugging tests in Visual Studio

## The symptom

`Debug All Tests` (Ctrl+R, Ctrl+A) stops on about thirty exceptions, while a plain run is clean. All are
thrown on purpose: the suite asserts a wrong password, damaged data, a refused write, a locked keeper.

## Why it happens

Two independent debugger rules fire:

- **Break When Thrown** — the checkboxes in Exception Settings.
- **The user-unhandled rule of Just My Code** — it fires even with every checkbox cleared, whenever an
  exception leaves our code into someone else's. `.Should().Throw<T>()` and `Assert.Throws` do exactly
  that: NUnit or AwesomeAssertions catch the throw.

So clearing the checkboxes alone changes nothing.

## The fix

Both steps are needed:

1. Press Ctrl+Alt+E and clear the root checkbox of **Common Language Runtime Exceptions**.
2. Right-click the same node and check **Continue When Unhandled in User Code**.

Turning off Tools > Options > Debugging > **Enable Just My Code** also does the second step, but then the
debugger steps into library code and the call stack fills with foreign frames.

## What it does not change

Nothing outside the debugger: `Run All Tests`, `dotnet test` and CI attach none. No exception is swallowed
and no `catch` is skipped; only the pause is gone.

The second setting also silences unexpected exceptions that a library catches. While chasing an obscure
failure, turn it back on for the search.

## Why this is not in the repository

The checkboxes live in the binary per-user `.suo` inside `.vs`, and Just My Code is a global setting of the
IDE. `.editorconfig`, `.runsettings` and `Directory.Build.props` reach none of it, and an exported
`.vssettings` carries only the Just My Code half.

Cleaning `.vs`, updating the IDE or opening the solution from another folder (a fresh clone, a worktree)
loses the settings; repeat the two steps.

## Calls to Debugger.Break

`Debugger.Break()` stops the debugger whatever is configured, so such calls are guarded by
`IsRunningFromNUnit()`, as in `SerilogExtensions` and `EntityLoader`. If the debugger still stops after both
steps, look for an unguarded one.
