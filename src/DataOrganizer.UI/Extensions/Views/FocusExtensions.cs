using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace DataOrganizer.UI.Extensions.Views;

/// <summary>
/// Tells whether the content of a tab may take the keyboard focus as it is shown.
/// </summary>
internal static class FocusExtensions
{
	#region Methods
	/// <summary>
	/// Returns <c>true</c> while the keyboard focus is nowhere or in the tabs that show <paramref name="visual" />.
	/// </summary>
	public static bool IsFocusInTabsOrNowhere(this Visual visual)
	{
		return TopLevel.GetTopLevel(visual)?.FocusManager?.GetFocusedElement() is null
			|| visual.FindAncestorOfType<TabControl>() is { IsKeyboardFocusWithin: true };
	}
	#endregion
}
