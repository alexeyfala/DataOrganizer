using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Opens what the content search has found: the contents in the built-in editor, a note in the tree.
/// </summary>
public interface IMatchOpener
{
	#region Methods
	/// <summary>
	/// Shows a place in a file; the user is told when the file is open in the operating system, and then nothing opens.
	/// </summary>
	void Open(FileDto file, EditorTargetBase target);

	/// <summary>
	/// Shows an object in the tree and opens its note at the match of <paramref name="query" /> nearest to
	/// <paramref name="offset" />; without a match the note stays closed, and the user is told.
	/// </summary>
	void OpenNote(
		ExplorerItemDtoBase item,
		TextQuery query,
		int offset);
	#endregion
}
