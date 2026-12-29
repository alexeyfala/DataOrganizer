using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Behaviors;
using System.Reflection;
using Action = System.Action;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Shows controls under test in a window of the headless platform.
/// </summary>
internal static class HeadlessWindow
{
	#region Methods
	/// <summary>
	/// Makes the window inactive, as a click in another program does.
	/// </summary>
	public static void Deactivate(Window window)
	{
		// The headless platform never does it by itself, and Avalonia's reference assemblies hide the handler.
		Action deactivated = (Action)typeof(IWindowBaseImpl)
			.GetProperty("Deactivated")!
			.GetValue(window.PlatformImpl)!;

		deactivated();

		Dispatcher
			.UIThread
			.RunJobs();
	}

	/// <summary>
	/// Opens the popup as a window of its own, as on the desktop systems, and returns that window.
	/// </summary>
	public static PopupRoot OpenNativePopup(Popup popup)
	{
		object platformWindow = TopLevel
			.GetTopLevel(popup)!
			.PlatformImpl!;

		AvaloniaHeadlessPlatformOptions options = (AvaloniaHeadlessPlatformOptions)platformWindow
			.GetType()
			.GetField("_options", BindingFlags.Instance | BindingFlags.NonPublic)!
			.GetValue(platformWindow)!;

		// The windows of all tests share the options, and a popup reads them only while it opens.
		options.OverlayPopups = false;

		try
		{
			popup.Open();
		}
		finally
		{
			options.OverlayPopups = true;
		}

		Dispatcher
			.UIThread
			.RunJobs();

		return (PopupRoot)TopLevel.GetTopLevel(popup.Child)!;
	}

	/// <summary>
	/// Shows the content in a window of a fixed size and lets the layout settle.
	/// </summary>
	public static Window Show(
		Control content,
		double width = 800.0,
		double height = 600.0)
	{
		Window window = new()
		{
			Content = content,
			Height = height,
			Width = width
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		return window;
	}

	/// <summary>
	/// Shows the content in the Fluent theme, as the text editors take it, in a window of a fixed size and lets the layout
	/// settle.
	/// </summary>
	public static Window ShowInFluentTheme(Control content)
	{
		Interaction
			.GetBehaviors(content)
			.Add(new FluentThemeBehavior());

		return Show(content);
	}
	#endregion
}
