using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a match in the text of a file.
/// </summary>
internal sealed class TextMatchRowViewModel : MatchRowViewModelBase
{
	#region Properties
	/// <inheritdoc cref="TextMatch" />
	public TextMatch Match { get; }

	/// <inheritdoc />
	public override string Name => Match.Piece;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="TextMatchRowViewModel" /> class.
	/// </summary>
	public TextMatchRowViewModel(ExplorerItemDtoBase item, TextMatch match) : base(item, level: 0) => Match = match;
	#endregion

	#region Methods
	/// <inheritdoc />
	public override void Open(IMatchOpener opener, TextQuery query)
	{
		TextTarget target = new()
		{
			Offset = Match.Offset,
			Query = query
		};

		opener.Open((FileDto)Item, target);
	}
	#endregion
}
