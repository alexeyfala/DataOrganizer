using Avalonia;
using DataOrganizer.Shared.Common;

namespace DataOrganizer.UI.Extensions;

/// <summary>
/// Sets up the Avalonia application for the entry points.
/// </summary>
public static class AppBuilderExtensions
{
	#region Methods
	/// <summary>
	/// Sends the log of Avalonia to the debug output of the system, in the Debug build only.
	/// </summary>
	public static AppBuilder LogToTraceInDebug(this AppBuilder builder)
	{
		// The entries may quote the user's data, and other programs read that output: on Linux it is stored in the syslog.
		return AppInfo.IsDebug
			? builder.LogToTrace()
			: builder;
	}
	#endregion
}
