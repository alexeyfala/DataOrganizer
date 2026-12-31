using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a match in the note of the group or the record above it.
/// </summary>
internal sealed class NoteMatchRowViewModel : DatasetRowViewModelBase
{
	#region Properties
	/// <inheritdoc cref="TextMatch" />
	public TextMatch Match { get; }

	/// <inheritdoc />
	public override string Name => $"{Strings.Note}: {Match.Piece}";
	#endregion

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
	public NoteMatchRowViewModel(DatasetRowViewModelBase owner, TextMatch match) : base(owner.Item, owner.Level + 1)
	{
		_owner = owner;

		Match = match;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override RecordTarget CreateTarget(TextQuery query)
	{
		// The owner alone may stand for no match, and the match in its note may be gone.
		return _owner.CreateTarget(query) with
		{
			NoteOffset = Match.Offset,
			Query = query
		};
	}
	#endregion
}
