using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Base of the view models of the rows of a group or a record of a dataset, which are shifted by their place in it.
/// </summary>
internal abstract class DatasetRowViewModelBase : MatchRowViewModelBase
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetRowViewModelBase" /> class.
	/// </summary>
	protected DatasetRowViewModelBase(ExplorerItemDtoBase item, int level) : base(item, level)
	{
	}
	#endregion

	#region Methods
	/// <summary>
	/// Describes the group or the record of the row among the results of <paramref name="query" />.
	/// </summary>
	public abstract RecordTarget CreateTarget(TextQuery query);

	/// <inheritdoc />
	public override void Open(IMatchOpener opener, TextQuery query) => opener.Open((FileDto)Item, CreateTarget(query));
	#endregion
}
