using System.Diagnostics;

namespace DataOrganizer.Build;

/// <summary>
/// Runs command-line tools from the root of the repository.
/// </summary>
internal static class ExternalTool
{
	#region Methods
	/// <summary>
	/// Runs a tool to its end and returns what it wrote to the standard output, without the whitespace around it.
	/// </summary>
	/// <exception cref="InvalidOperationException">The tool did not start or ended with an error.</exception>
	public static string Read(string name, params IEnumerable<string> arguments)
	{
		using Process process = Start(name, arguments, readsOutput: true);

		string output = process.StandardOutput.ReadToEnd().Trim();

		WaitForSuccess(name, process);

		return output;
	}

	/// <summary>
	/// Runs a tool to its end, with its output in the console.
	/// </summary>
	/// <exception cref="InvalidOperationException">The tool did not start or ended with an error.</exception>
	public static void Run(string name, params IEnumerable<string> arguments)
	{
		using Process process = Start(name, arguments, readsOutput: false);

		WaitForSuccess(name, process);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Starts a tool in the root of the repository.
	/// </summary>
	private static Process Start(
		string name,
		IEnumerable<string> arguments,
		bool readsOutput)
	{
		ProcessStartInfo start = new(name, arguments)
		{
			RedirectStandardOutput = readsOutput,
			WorkingDirectory = RepositoryPaths.Root
		};

		return Process.Start(start) ?? throw new InvalidOperationException($"{name} did not start.");
	}

	/// <summary>
	/// Waits for the end of a tool and fails when it reports an error.
	/// </summary>
	private static void WaitForSuccess(string name, Process process)
	{
		process.WaitForExit();

		if (process.ExitCode != 0)
		{
			throw new InvalidOperationException($"{name} ended with code {process.ExitCode}.");
		}
	}
	#endregion
}
