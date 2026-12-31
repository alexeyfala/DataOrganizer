using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a match in the note of the folder, the file or the dataset above it.
/// </summary>
internal sealed class ObjectNoteRowViewModel : NoteRowViewModelBase
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ObjectNoteRowViewModel" /> class.
	/// </summary>
	public ObjectNoteRowViewModel(ExplorerItemDtoBase item, TextMatch match) : base(
		item,
		level: 0,
		match)
	{
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override void Open(IMatchOpener opener, TextQuery query)
	{
		opener.OpenNote(
			Item,
			query,
			Match.Offset);
	}
	#endregion
}
