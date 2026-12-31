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
	/// Creates a <see cref="FoundGroup" />.
	/// </summary>
	public static FoundGroup CreateFoundGroup(
		string name = "group",
		int position = 0,
		string outerPath = "",
		string? note = null)
	{
		return new()
		{
			Name = name,
			Note = note,
			OuterPath = outerPath,
			Position = position
		};
	}

	/// <summary>
	/// Creates a <see cref="GroupMatch" />.
	/// </summary>
	public static GroupMatch CreateGroupMatch(
		FoundGroup? group = null,
		bool isNameMatch = true,
		TextMatch? noteMatch = null)
	{
		return new()
		{
			Group = group ?? CreateFoundGroup(),
			IsNameMatch = isNameMatch,
			NoteMatch = noteMatch
		};
	}

	/// <summary>
	/// Creates an <see cref="ObjectSearchResult" /> with <paramref name="matches" /> or the required number of matches in a text.
	/// </summary>
	public static ObjectSearchResult CreateObjectSearchResult(
		ExplorerItemDtoBase? item = null,
		int matchCount = 0,
		ObjectSearchStatus status = ObjectSearchStatus.Searched,
		ContentMatchBase[]? matches = null)
	{
		return new()
		{
			Item = item ?? ItemDtoFactory.CreateFileDto(),
			Matches = matches ?? [.. Enumerable.Range(1, matchCount).Select(static x => CreateTextMatch(x))],
			Status = status
		};
	}

	/// <summary>
	/// Creates a <see cref="RecordMatch" />; its value is hidden while <paramref name="value" /> is <c>null</c>.
	/// </summary>
	public static RecordMatch CreateRecordMatch(
		string? key = "key",
		string? value = "needle",
		FoundGroup? group = null,
		bool isValueMatch = true,
		string? note = null,
		TextMatch? noteMatch = null,
		int position = 0,
		bool isLink = false)
	{
		return new()
		{
			Group = group,
			IsHidden = value is null,
			IsLink = isLink,
			IsValueMatch = isValueMatch,
			Key = key,
			Note = note,
			NoteMatch = noteMatch,
			Position = position,
			Value = value
		};
	}

	/// <summary>
	/// Creates a <see cref="TextMatch" /> of the word "needle" in a line.
	/// </summary>
	public static TextMatch CreateTextMatch(
		int lineNumber = 1,
		string lead = "",
		int offset = 0)
	{
		return new()
		{
			LineNumber = lineNumber,
			MatchLength = 6,
			MatchStart = lead.Length,
			Offset = offset,
			Piece = $"{lead}needle {lineNumber}"
		};
	}
	#endregion
}
