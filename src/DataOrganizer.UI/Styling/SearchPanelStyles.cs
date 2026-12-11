using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using AvaloniaEdit.Search;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.UI.Styling;

/// <summary>
/// Styles of the search panel of the text editors: no margin on the right, and a tip in the language of the app for its
/// close button, which the theme of the package leaves with a glyph alone.
/// </summary>
internal sealed class SearchPanelStyles : Styles
{
	#region Constructors
	/// <summary>
	/// Builds the styles in code, as markup cannot pick a button of the template by its command.
	/// </summary>
	public SearchPanelStyles()
	{
		// The theme of the package keeps the panel off a scroll bar lying over the text; the editors of the app keep their
		// scroll bars beside the text already.
		Add(new Style(static x => x.OfType<SearchPanel>())
		{
			Setters =
			{
				new Setter(Layoutable.MarginProperty, new Thickness(0.0))
			}
		});

		Add(new Style(static x => x
			.OfType<SearchPanel>()
			.Template()
			.OfType<Button>()
			.PropertyEquals(Button.CommandProperty, SearchCommands.CloseSearchPanel))
		{
			Setters =
			{
				new Setter(ToolTip.TipProperty, Strings.Close)
			}
		});
	}
	#endregion
}
