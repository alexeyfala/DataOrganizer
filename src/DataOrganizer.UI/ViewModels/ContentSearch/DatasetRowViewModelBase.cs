using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Base of the view models of the rows of a dataset, which are shifted by their place in it.
/// </summary>
internal abstract class DatasetRowViewModelBase : ContentSearchRowViewModelBase
{
	#region Properties
	/// <summary>
	/// Number of steps the row is shifted by: none for a group and for a record outside groups, one for a record of a group,
	/// one more than its owner for a match in a note.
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
	/// <inheritdoc />
	public abstract override RecordTarget CreateTarget(TextQuery query);
	#endregion
}
