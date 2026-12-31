using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using System.Linq;

namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Tells input that comes from an element apart from input that only passes through it.
/// </summary>
internal static class InputSourceHelper
{
	#region Methods
	/// <summary>
	/// Returns <c>true</c> when <paramref name="source" /> is <paramref name="element" /> or lies in its visual subtree.
	/// </summary>
	/// <remarks>
	/// Routed events travel the logical tree, so input from a popup opened inside the element reaches it too, though the
	/// popup content lives in a visual root of its own.
	/// </remarks>
	public static bool IsFromVisualSubtree(Visual element, object? source)
	{
		return source is Visual visual
			&& (ReferenceEquals(visual, element) || element.IsVisualAncestorOf(visual));
	}

	/// <summary>
	/// Returns <c>true</c> when <paramref name="source" /> lies on a button or a link inside <paramref name="element" />.
	/// </summary>
	public static bool IsOnButton(Visual element, Visual source)
	{
		return source
			.GetSelfAndLogicalAncestors()
			.TakeWhile(x => x != element)
			.OfType<Button>()
			.Any();
	}
	#endregion
}
