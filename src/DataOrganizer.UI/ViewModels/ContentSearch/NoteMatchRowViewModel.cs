using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a match in the note of the group or the record above it.
/// </summary>
internal sealed class NoteMatchRowViewModel : NoteRowViewModelBase
{
	#region Data
	/// <summary>
	/// Row of the group or the record that has the note.
	/// </summary>
	private readonly DatasetRowViewModelBase _owner;
	#endregion

	#region Constructors
	/// <summary>
	/// Shifts the row one step further than <paramref name="owner" />.
	/// </summary>
	public NoteMatchRowViewModel(DatasetRowViewModelBase owner, TextMatch match) : base(
		owner.Item,
		owner.Level + 1,
		match)
	{
		_owner = owner;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override void Open(IMatchOpener opener, TextQuery query)
	{
		// The owner alone may stand for no match, and the match in its note may be gone.
		RecordTarget target = _owner.CreateTarget(query) with
		{
			NoteOffset = Match.Offset,
			Query = query
		};

		opener.Open((FileDto)Item, target);
	}
	#endregion
}
