using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Hierarchy.Dto;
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

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteMatchRowViewModel" /> class.
	/// </summary>
	public NoteMatchRowViewModel(
		ExplorerItemDtoBase item,
		int level,
		TextMatch match) : base(item, level)
	{
		Match = match;
	}
	#endregion
}
