using Serilog.Events;
using System.ComponentModel;

namespace DataOrganizer.Infrastructure.AppInstance.Interfaces;

/// <summary>
/// Options of the launch, read from the command line.
/// </summary>
public interface ICommandLineOptions
{
	#region Properties
	/// <summary>
	/// Lowest level of the entries written to the log, <see cref="LogEventLevel.Information" /> by default.
	/// </summary>
	[Description("Write Debug entries to the log too, by default Information and above.")]
	LogEventLevel MinimumLogEventLevel { get; }

	/// <summary>
	/// Show help information.
	/// </summary>
	[Description("Show help information.")]
	bool PrintHelp { get; }

	/// <summary>
	/// Show console window to view logs.
	/// </summary>
	[Description("Show console window to view logs.")]
	bool ShowConsole { get; }
	#endregion

	#region Methods
	/// <summary>
	/// Returns help information.
	/// </summary>
	string GetHelp();
	#endregion
}
