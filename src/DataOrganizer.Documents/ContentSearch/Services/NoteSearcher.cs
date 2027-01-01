using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Notes.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Services;

/// <summary>
/// Searches the notes of folders, files and datasets.
/// </summary>
internal sealed class NoteSearcher : IObjectSearcher
{
	#region Properties
	/// <inheritdoc />
	public ContentSearchScopes Scope => ContentSearchScopes.Notes;
	#endregion

	#region Data
	/// <inheritdoc cref="INoteCipher" />
	private readonly INoteCipher _noteCipher;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteSearcher" /> class.
	/// </summary>
	public NoteSearcher(INoteCipher noteCipher) => _noteCipher = noteCipher;
	#endregion

	#region Methods
	/// <inheritdoc />
	/// <remarks>
	/// An object without a note is searched too, as a file without text is.
	/// </remarks>
	public bool CanSearch(ExplorerItemDtoBase item) => true;

	/// <inheritdoc />
	public Task<ObjectSearchResult> SearchAsync(
		ExplorerItemDtoBase item,
		TextQuery query,
		int limit,
		CancellationToken token)
	{
		// Stryker disable once String : any text without a match stands for no text
		string? note = item.Note is null or []
			? string.Empty
			: _noteCipher.Decode(item);

		// Stryker disable once String : any text without a match stands for no text
		return Task.FromResult(new ObjectSearchResult
		{
			Item = item,
			Matches = [.. FindFirst(note ?? string.Empty, query)],
			Status = note is null ? GetRefusedStatus(item) : ObjectSearchStatus.Searched
		});
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the first match in a note, as a note takes one row of the results.
	/// </summary>
	private static IEnumerable<ObjectNoteMatch> FindFirst(string note, TextQuery query)
	{
		return TextMatchFinder
			.Find(note, query)
			.Take(1)
			.Select(static x => new ObjectNoteMatch(x));
	}

	/// <summary>
	/// Tells why the note of <paramref name="item" /> did not open.
	/// </summary>
	private static ObjectSearchStatus GetRefusedStatus(ExplorerItemDtoBase item)
	{
		return item.EncryptionStatus == EncryptionStatus.Encrypted
			? ObjectSearchStatus.Closed
			: ObjectSearchStatus.Unreadable;
	}
	#endregion
}
