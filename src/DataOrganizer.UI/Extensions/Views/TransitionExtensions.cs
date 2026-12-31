using Avalonia.Controls;
using Avalonia.Threading;

namespace DataOrganizer.UI.Extensions.Views;

/// <summary>
/// Lets controls take a new state without their transitions.
/// </summary>
internal static class TransitionExtensions
{
	#region Data
	/// <summary>
	/// Class of an element whose transitions the themes of Material, and the app's styles that follow them, leave out.
	/// </summary>
	private const string NoTransitionsClass = "no-transitions";
	#endregion

	#region Methods
	/// <summary>
	/// Turns off the transitions of <paramref name="control" />, a running one too, until the bindings and the layout have
	/// taken its new state.
	/// </summary>
	public static void SkipTransitions(this Control control)
	{
		// The class goes on the control alone: Material's TransitionAssist.DisableTransitions is inherited and would put it
		// on every element of the view, and take it off again, restyling them all twice.
		control.Classes.Set(NoTransitionsClass, true);

		Dispatcher
			.UIThread
			.Post(() => control.Classes.Set(NoTransitionsClass, false), DispatcherPriority.Background);
	}
	#endregion
}
