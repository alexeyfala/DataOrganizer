using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using DataOrganizer.UI.Controls;

namespace DataOrganizer.UI.Extensions.Views;

/// <summary>
/// Tells whether a tab or its content may take the keyboard focus as it is shown.
/// </summary>
internal static class FocusExtensions
{
	#region Methods
	/// <summary>
	/// Returns <c>true</c> while <paramref name="visual" /> may take the keyboard focus from the tabs that show it, from
	/// nowhere or, with <paramref name="fromElsewhere" />, from elsewhere in the window.
	/// </summary>
	public static bool CanTakeFocus(this Visual visual, bool fromElsewhere)
	{
		TabControl? tabs = visual.FindAncestorOfType<TabControl>(includeSelf: true);

		if (tabs is { IsKeyboardFocusWithin: true })
		{
			return true;
		}

		// What is typed on after a tab has closed from outside must not get into the tab in its place.
		if (tabs is DocumentTabControl { IsFocusWithheld: true })
		{
			return false;
		}

		// The focus elsewhere in the window, such as in a tree a tab was closed from, stays where it is.
		return fromElsewhere || TopLevel.GetTopLevel(visual)?.FocusManager?.GetFocusedElement() is null;
	}
	#endregion
}
