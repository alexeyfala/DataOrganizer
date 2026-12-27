using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;

/// <summary>
/// Factory methods that build results of the content search.
/// </summary>
internal static class SearchResultFactory
{
	#region Methods
	/// <summary>
	/// Creates a <see cref="ContentSearchReport" /> with <paramref name="results" />.
	/// </summary>
	public static ContentSearchReport CreateContentSearchReport(ContentSearchState state = ContentSearchState.Completed, params ObjectSearchResult[] results)
	{
		return new()
		{
			Results = results,
			State = state
		};
	}

	/// <summary>
	/// Creates an <see cref="ObjectSearchResult" /> with the required number of matches.
	/// </summary>
	public static ObjectSearchResult CreateObjectSearchResult(
		ExplorerItemDtoBase? item = null,
		int matchCount = 0,
		ObjectSearchStatus status = ObjectSearchStatus.Searched)
	{
		return new()
		{
			Item = item ?? ItemDtoFactory.CreateFileDto(),
			Matches = [.. Enumerable.Range(1, matchCount).Select(static x => CreateTextMatch(x))],
			Status = status
		};
	}

	/// <summary>
	/// Creates a <see cref="TextMatch" /> of the word "needle" in a line.
	/// </summary>
	public static TextMatch CreateTextMatch(int lineNumber = 1, string lead = "")
	{
		return new()
		{
			LineNumber = lineNumber,
			MatchLength = 6,
			MatchStart = lead.Length,
			Piece = $"{lead}needle {lineNumber}"
		};
	}
	#endregion
}
