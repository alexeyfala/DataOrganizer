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
	#region Properties
	/// <summary>
	/// Number of steps the row is shifted by: none for a group, for a record outside groups and for the note of an object, one
	/// for a record of a group, one more than its owner for a match in the note of a group or a record.
	/// </summary>
	public int Level { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetRowViewModelBase" /> class.
	/// </summary>
	protected DatasetRowViewModelBase(ExplorerItemDtoBase item, int level) : base(item) => Level = level;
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
