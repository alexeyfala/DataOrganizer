using Avalonia.Controls;
using System;

namespace DataOrganizer.UI.Extensions.Views;

/// <summary>
/// Reads the selection of a text block with links.
/// </summary>
internal static class SelectableTextBlockExtensions
{
	#region Methods
	/// <summary>
	/// Returns the selected text, each link in it as its address.
	/// </summary>
	public static string GetSelectedText(this SelectableTextBlock textBlock)
	{
		return textBlock.Inlines is { Count: > 0 } inlines
			? inlines.GetText(
				Math.Min(textBlock.SelectionStart, textBlock.SelectionEnd),
				Math.Max(textBlock.SelectionStart, textBlock.SelectionEnd))
			: textBlock.SelectedText;
	}
	#endregion
}
