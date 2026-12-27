using DataOrganizer.Documents.TextProcessing.Dto;

namespace DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;

/// <summary>
/// Factory methods that build queries of a text search.
/// </summary>
internal static class TextQueryFactory
{
	#region Methods
	/// <summary>
	/// Creates a <see cref="TextQuery" />.
	/// </summary>
	public static TextQuery CreateTextQuery(
		string text = "needle",
		bool matchCase = false,
		bool wholeWord = false)
	{
		return new()
		{
			MatchCase = matchCase,
			Text = text,
			WholeWord = wholeWord
		};
	}
	#endregion
}
