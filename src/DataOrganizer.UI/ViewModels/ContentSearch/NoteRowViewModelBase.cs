using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Base of the view models of the rows of a match in a note, below the owner of the note.
/// </summary>
internal abstract class NoteRowViewModelBase : MatchRowViewModelBase
{
	#region Properties
	/// <inheritdoc cref="DatasetRowViewModelBase.Level" />
	public int Level { get; }

	/// <inheritdoc cref="TextMatch" />
	public TextMatch Match { get; }

	/// <inheritdoc />
	public override string Name => $"{Strings.Note}: {Match.Piece}";
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="NoteRowViewModelBase" /> class.
	/// </summary>
	protected NoteRowViewModelBase(
		ExplorerItemDtoBase item,
		int level,
		TextMatch match) : base(item)
	{
		Level = level;

		Match = match;
	}
	#endregion
}
