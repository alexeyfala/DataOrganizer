using DataOrganizer.Infrastructure.AppInstance.Constants;
using DataOrganizer.Shared.Common;

namespace DataOrganizer.Infrastructure.AppInstance.Helpers;

/// <summary>
/// Completes command line arguments.
/// </summary>
public static class CommandLineHelper
{
	#region Methods
	/// <summary>
	/// Adds command line arguments for Debug mode.
	/// </summary>
	public static string[] AddDebugArgs(string[] args)
	{
		if (AppInfo.IsDebug)
		{
			return
			[
				.. args,
				CommandLineArguments.ConsoleArg,
				CommandLineArguments.DebugArg
			];
		}

		return args;
	}
	#endregion
}
