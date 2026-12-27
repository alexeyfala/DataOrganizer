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
}
