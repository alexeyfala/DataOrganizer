using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row that names a group of a dataset with the groups around it: a group found or one that heads the
/// records found in it.
/// </summary>
internal sealed class GroupRowViewModel : DatasetRowViewModelBase
{
	#region Properties
	/// <inheritdoc cref="FoundGroup" />
	public FoundGroup Group { get; }

	/// <inheritdoc />
	public override string Name => Group.Path;

	/// <summary>
	/// Query highlighted in the name of the group; <c>null</c> when the row does not stand for a match in the name.
	/// </summary>
	public TextQuery? Query { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="GroupRowViewModel" /> class.
	/// </summary>
	public GroupRowViewModel(
		ExplorerItemDtoBase item,
		FoundGroup group,
		TextQuery? query) : base(item, level: 0)
	{
		Group = group;

		Query = query;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override RecordTarget CreateTarget(TextQuery query)
	{
		return new()
		{
			IsGroup = true,
			Name = Group.Name,
			NoteOffset = null,
			Position = Group.Position,
			Query = Query
		};
	}
	#endregion
}
