using CommunityToolkit.Mvvm.ComponentModel;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of a row of the results of the content search.
/// </summary>
internal abstract class ContentSearchRowViewModelBase : ObservableObject
{
	#region Properties
	/// <summary>
	/// The object the row belongs to.
	/// </summary>
	public ExplorerItemDtoBase Item { get; }

	/// <summary>
	/// Text of the row, its name for screen readers and UI Automation too.
	/// </summary>
	public abstract string Name { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ContentSearchRowViewModelBase" /> class.
	/// </summary>
	protected ContentSearchRowViewModelBase(ExplorerItemDtoBase item) => Item = item;
	#endregion

	#region Methods
	/// <summary>
	/// Describes the place that the row stands for among the results of <paramref name="query" />; <c>null</c> when a row opens
	/// nothing.
	/// </summary>
	public abstract EditorTargetBase? CreateTarget(TextQuery query);
	#endregion
}
