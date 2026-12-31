using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using System.Collections.Generic;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Builds the rows of the matches found in an object.
/// </summary>
internal static class MatchRowBuilder
{
	#region Methods
	/// <summary>
	/// Returns the rows of <paramref name="matches" /> in their order. The records of a group follow a row that names it,
	/// again after the records of another group, and a match in a note follows its owner.
	/// </summary>
	public static IEnumerable<MatchRowViewModelBase> Build(
		ExplorerItemDtoBase item,
		IEnumerable<ContentMatchBase> matches,
		TextQuery query)
	{
		FoundGroup? current = null;

		foreach (ContentMatchBase match in matches)
		{
			switch (match)
			{
				case ObjectNoteMatch note:
					yield return new ObjectNoteRowViewModel(item, note.Match);
					break;

				case TextMatch text:
					yield return new TextMatchRowViewModel(item, text);
					break;

				case GroupMatch group:
					current = group.Group;

					GroupRowViewModel groupRow = new(
						item,
						group.Group,
						group.IsNameMatch ? query : null);

					yield return groupRow;

					if (group.NoteMatch is { } groupNote)
					{
						yield return new NoteMatchRowViewModel(groupRow, groupNote);
					}

					break;

				case RecordMatch record:
					if (record.Group is { } owner && owner.Position != current?.Position)
					{
						yield return new GroupRowViewModel(item, owner, query: null);
					}

					current = record.Group;

					RecordRowViewModelBase row = record.Key is null
						? new ValueRowViewModel(item, record, query)
						: new KeyValueRowViewModel(item, record, query);

					yield return row;

					if (record.NoteMatch is { } recordNote)
					{
						yield return new NoteMatchRowViewModel(row, recordNote);
					}

					break;
			}
		}
	}
	#endregion
}
