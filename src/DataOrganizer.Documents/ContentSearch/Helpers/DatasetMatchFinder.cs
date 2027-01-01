using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.DatasetRecords.Helpers;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Shared.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.Documents.ContentSearch.Helpers;

/// <summary>
/// Finds the groups and the records of a dataset that match a query.
/// </summary>
internal static class DatasetMatchFinder
{
	#region Data
	/// <summary>
	/// Text between the names of nested groups.
	/// </summary>
	private const string PathSeparator = " / ";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the matches of <paramref name="query" /> in the order of the records, one for each group or record however
	/// many of its texts match.
	/// </summary>
	public static IEnumerable<ContentMatchBase> Find(IReadOnlyList<DatasetRecordBase> records, TextQuery query)
	{
		Dictionary<DatasetRecordBase, FoundGroup> owners = [];

		int position = 0;

		foreach (DatasetRecordBase record in DatasetRecordTree.FlattenInOrder(records))
		{
			FoundGroup? owner = owners.GetValueOrDefault(record);

			ContentMatchBase? match = record switch
			{
				RecordsGroup group => MatchGroup(group, EnterGroup(group, owner, position, owners), query),
				ValueRecordBase value => MatchRecord(value, owner, position, query)
			};

			if (match is not null)
			{
				yield return match;
			}

			position++;
		}
	}

	/// <summary>
	/// Whether the name or the note of a group matches, or the key, the value or the note of a record, a hidden value too.
	/// </summary>
	public static bool IsMatch(DatasetRecordBase record, TextQuery query)
	{
		return HasMatch(record.Note, query) || record switch
		{
			RecordsGroup group => HasMatch(group.Name, query),
			ValueRecordBase value => HasMatch(value.Value, query) || HasMatch(DatasetRecordNames.GetKey(value), query)
		};
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a group for the matches in it and notes it in <paramref name="owners" /> for each of its own records.
	/// </summary>
	private static FoundGroup EnterGroup(
		RecordsGroup group,
		FoundGroup? owner,
		int position,
		Dictionary<DatasetRecordBase, FoundGroup> owners)
	{
		FoundGroup entered = new()
		{
			Name = group.Name,
			Note = group.Note,
			OuterPath = owner is null ? string.Empty : owner.Path + PathSeparator,
			Position = position
		};

		foreach (DatasetRecordBase child in group.Children)
		{
			owners[child] = entered;
		}

		return entered;
	}

	/// <summary>
	/// Returns the first match in a note; <c>null</c> without one.
	/// </summary>
	private static TextMatch? FindInNote(string? note, TextQuery query)
	{
		// Stryker disable once String : any text without a match stands for no text
		return TextMatchFinder
			.Find(note ?? string.Empty, query)
			.FirstOrDefault();
	}

	/// <summary>
	/// Whether <paramref name="text" /> holds a match.
	/// </summary>
	private static bool HasMatch(string? text, TextQuery query)
	{
		// Stryker disable once String : any text without a match stands for no text
		return TextQueryFinder
			.Find(text ?? string.Empty, query)
			.Any();
	}

	/// <summary>
	/// Returns the match in the name or the note of a group; <c>null</c> without one.
	/// </summary>
	private static GroupMatch? MatchGroup(
		RecordsGroup group,
		FoundGroup found,
		TextQuery query)
	{
		if (!IsMatch(group, query))
		{
			return null;
		}

		return new()
		{
			Group = found,
			IsNameMatch = HasMatch(group.Name, query),
			NoteMatch = FindInNote(group.Note, query)
		};
	}

	/// <summary>
	/// Returns the match in the key, the value or the note of a record; <c>null</c> without one.
	/// </summary>
	private static RecordMatch? MatchRecord(
		ValueRecordBase record,
		FoundGroup? owner,
		int position,
		TextQuery query)
	{
		if (!IsMatch(record, query))
		{
			return null;
		}

		// An empty value has nothing to hide, as in the editor, which masks none.
		bool isHidden = record.IsHidden && !string.IsNullOrEmpty(record.Value);

		return new()
		{
			Group = owner,
			IsHidden = isHidden,
			IsLink = record.Value.IsUriFormat(),
			IsValueMatch = HasMatch(record.Value, query),
			Key = DatasetRecordNames.GetKey(record),
			Note = record.Note,
			NoteMatch = FindInNote(record.Note, query),
			Position = position,
			Value = isHidden ? null : record.Value
		};
	}
	#endregion
}
