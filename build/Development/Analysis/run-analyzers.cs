// Pairs with Code_Analysis.md.

#:package System.CommandLine
#:include ../../Shared/Analysis/AnalyzerRun.cs
#:include ../../Shared/Analysis/CompilerLog.cs
#:include ../../Shared/Analysis/Finding.cs
#:include ../../Shared/Analysis/FindingParser.cs
#:include ../../Shared/Analysis/ReportPatterns.cs
#:include ../../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Diagnostics;
using System.Text;

RootCommand command =
[
	with(
		"Runs every analyzer over the solution and the programs of build and keeps the output for the reports: " +
		"rebuilds them and runs dotnet format without changing the code. A failed build or a crash of dotnet format ends " +
		"the program with exit code 1.")
];

command.SetAction(static (_, cancellationToken) => RunAnalyzersAsync(cancellationToken));

return await command
	.Parse(args)
	.InvokeAsync()
	.ConfigureAwait(false);

static async Task<int> RunAnalyzersAsync(CancellationToken cancellationToken)
{
	AnalyzerRun run = AnalyzerRun.Create();

	string programFolder = Path.Combine(RepositoryPaths.Root, "build");

	// The shared files of the programs are checked as parts of the programs that include them.
	string[] programs =
	[
		.. Directory
			.EnumerateFiles(programFolder, "*.cs", SearchOption.AllDirectories)
			.Where(x => !Path.GetRelativePath(programFolder, x).StartsWith($"Shared{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
			.Order(StringComparer.OrdinalIgnoreCase)
	];

	string[] targets = [RepositoryPaths.SolutionFile, .. programs];

	// This program runs from its own build in Debug, which it holds, so the programs build in Release.
	string[][] builds =
	[
		["build", RepositoryPaths.SolutionFile, "--no-incremental", "-v", "q", "--nologo"],
		.. programs.Select(static x => (string[])["build", x, "--no-incremental", "-c", "Release", "-v", "q", "--nologo"])
	];

	int commandCount = builds.Length + targets.Length;

	int commandNumber = 0;

	List<string> lines = [];

	bool buildFailed = false;

	DirectoryInfo logs = Directory.CreateTempSubdirectory();

	try
	{
		foreach (string[] arguments in builds)
		{
			ShowCommand(++commandNumber, commandCount, "build", arguments[1]);

			CommandResult build = await DotnetCommand
				.RunAsync([.. arguments, CompilerLog.GetArgument(logs.FullName)], invariantCulture: false, cancellationToken)
				.ConfigureAwait(false);

			lines.AddRange(build.Lines);

			buildFailed |= build.ExitCode != 0;
		}

		// Without the build, dotnet format reports the code as if no reference loaded, so its findings say nothing.
		if (buildFailed)
		{
			IEnumerable<string> errors = lines.Where(FindingParser.IsError).Select(static x => x.Trim()).Distinct(StringComparer.Ordinal);

			await Console.Error.WriteLineAsync(string.Join(Environment.NewLine, ["Build failed", .. errors]).AsMemory(), cancellationToken).ConfigureAwait(false);

			return 1;
		}

		lines.AddRange(logs.EnumerateFiles().SelectMany(static x => CompilerLog.ReadHints(x.FullName)));
	}
	finally
	{
		logs.Delete(recursive: true);
	}

	// The build leaves some rules of the code style to the editor, as IDE0001 and JSON001; dotnet format checks them.
	foreach (string target in targets)
	{
		ShowCommand(++commandNumber, commandCount, "format style", target);

		// Without --verify-no-changes, dotnet format would apply the fixes of the rules.
		CommandResult format = await DotnetCommand
			.RunAsync(["format", "style", target, "--verify-no-changes", "--severity", "info", "--no-restore"], invariantCulture: true, cancellationToken)
			.ConfigureAwait(false);

		// Code 2 tells of findings; any other error leaves the code unchecked.
		if (format.ExitCode is not (0 or 2))
		{
			await Console.Error.WriteLineAsync(string.Join(Environment.NewLine, [$"dotnet format style {RepositoryPaths.GetRelativePath(target)} failed", .. format.Lines]).AsMemory(), cancellationToken).ConfigureAwait(false);

			return 1;
		}

		lines.AddRange(format.Lines);
	}

	await File.WriteAllLinesAsync(run.OutputFile, lines, cancellationToken).ConfigureAwait(false);

	Console.WriteLine($"Output of the run: {run.OutputFile}");

	return 0;
}

// The output of the commands goes to the file alone, so without these lines a run looks hung.
static void ShowCommand(
	int number,
	int count,
	string name,
	string target)
{
	Console.WriteLine($"[{number}/{count}] {name} {RepositoryPaths.GetRelativePath(target)}");
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Exit code and output lines of a finished command.
	/// </summary>
	/// <param name="ExitCode">Exit code of the command.</param>
	/// <param name="Lines">Lines of its output, then of its error stream, where dotnet format writes its findings.</param>
	internal sealed record CommandResult(int ExitCode, IReadOnlyList<string> Lines);

	/// <summary>
	/// Runs dotnet commands from the root of the repository.
	/// </summary>
	internal static class DotnetCommand
	{
		#region Methods
		/// <summary>
		/// Runs a dotnet command to its end and collects its output.
		/// </summary>
		/// <param name="arguments">Arguments of the command.</param>
		/// <param name="invariantCulture">Whether the command runs in the invariant culture, the only way to make dotnet
		/// format write English; the build stays out of it, as it creates the cultures of the satellite resources.</param>
		/// <param name="cancellationToken">Cancels the wait for the command.</param>
		public static async Task<CommandResult> RunAsync(
			IEnumerable<string> arguments,
			bool invariantCulture,
			CancellationToken cancellationToken)
		{
			ProcessStartInfo start = new("dotnet", arguments)
			{
				RedirectStandardError = true,
				RedirectStandardOutput = true,
				StandardErrorEncoding = Encoding.UTF8,
				StandardOutputEncoding = Encoding.UTF8,
				WorkingDirectory = RepositoryPaths.Root
			};

			// The commands write UTF-8 in English, with a console or without one.
			start.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en";

			start.Environment["DOTNET_CLI_FORCE_UTF8_ENCODING"] = "true";

			if (invariantCulture)
			{
				start.Environment["DOTNET_SYSTEM_GLOBALIZATION_INVARIANT"] = "true";
			}

			using Process process = Process.Start(start) ?? throw new InvalidOperationException("dotnet did not start.");

			// Both streams are read at once: a full buffer of one would stall the process.
			Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);

			Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);

			await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

			string[] lines = [.. SplitLines(await output.ConfigureAwait(false)), .. SplitLines(await error.ConfigureAwait(false))];

			return new CommandResult(process.ExitCode, lines);
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Splits a text into its lines, none for an empty text.
		/// </summary>
		private static string[] SplitLines(string text)
		{
			return text.Length == 0 ? [] : text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
		}
		#endregion
	}
}
