using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Data.Converters;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.UI.Controls.Text;

namespace DataOrganizer.UI.Converters;

/// <summary>
/// Stateless one-way value converters of the results of the content search, referenced via x:Static.
/// </summary>
internal static class ContentSearchConverters
{
	#region Properties
	/// <summary>
	/// Margin of a row of a dataset that shifts it by the required number of steps from the names of the objects.
	/// </summary>
	public static FuncValueConverter<int, Thickness> LevelToMargin { get; } = new(static x => new Thickness(
		left: RowIndent + (x * LevelIndent),
		top: 0.0,
		right: 0.0,
		bottom: 0.0));

	/// <summary>
	/// Runs of the piece of a line with the match highlighted.
	/// </summary>
	public static FuncValueConverter<TextMatch?, InlineCollection?> MatchToInlines { get; } =
		new(static x => x is null
			? null
			: TextHighlight.CreateInlines(
				x.Piece,
				x.MatchStart,
				x.MatchLength));

	/// <inheritdoc cref="ContentSearchTotals.AsString" />
	public static FuncValueConverter<ContentSearchTotals?, string?> TotalsToText { get; } = new(static x => x?.AsString());
	#endregion

	#region Data
	/// <summary>
	/// Width of one step of a shifted row.
	/// </summary>
	private const double LevelIndent = 20.0;

	/// <summary>
	/// Shift of a row without steps.
	/// </summary>
	private const double RowIndent = 32.0;
	#endregion
}
