using Avalonia;
using DataOrganizer.UI;
using DataOrganizer.UI.Extensions;
using System;

namespace DataOrganizer.MacOS;

/// <summary>
/// Entry point of the application on macOS.
/// </summary>
internal static class Program
{
	#region Methods
	// Don't use any Avalonia, third-party APIs or any SynchronizationContext-reliant code before AppMain is called:
	// things aren't initialized yet.
	/// <summary>
	/// Starts the application with the classic desktop lifetime.
	/// </summary>
	[STAThread]
	public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
	#endregion

	#region Helpers
	// Don't remove: the visual designer also uses it.
	/// <summary>
	/// Builds the Avalonia application with its platform options.
	/// </summary>
	private static AppBuilder BuildAvaloniaApp()
	{
		return AppBuilder
			.Configure<App>()
			.UsePlatformDetect()
			.WithInterFont()
			.LogToTraceInDebug();
	}
	#endregion
}
