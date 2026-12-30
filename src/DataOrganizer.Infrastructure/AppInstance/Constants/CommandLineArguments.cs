using DataOrganizer.Infrastructure.AppInstance.Interfaces;

namespace DataOrganizer.Infrastructure.AppInstance.Constants;

/// <summary>
/// Arguments of the command line that the application understands.
/// </summary>
internal static class CommandLineArguments
{
	#region Data
	/// <inheritdoc cref="ICommandLineOptions.ShowConsole" />
	public const string ConsoleArg = "--console";

	/// <inheritdoc cref="ICommandLineOptions.MinimumLogEventLevel" />
	public const string DebugArg = "--debug";

	/// <inheritdoc cref="ICommandLineOptions.PrintHelp" />
	public const string HelpArg = "--help";
	#endregion
}
