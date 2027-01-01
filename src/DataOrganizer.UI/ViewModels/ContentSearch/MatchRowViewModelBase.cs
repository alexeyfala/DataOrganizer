using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// Base of the view models of the rows below the row of an object, each of which stands for a place in it.
/// </summary>
internal abstract class MatchRowViewModelBase : ContentSearchRowViewModelBase
{
	#region Properties
	/// <summary>
	/// Number of steps the row is shifted by: one for a record of a group, one more than its owner for a match in the note of a
	/// group or a record, none for the other rows.
	/// </summary>
	public int Level { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="MatchRowViewModelBase" /> class.
	/// </summary>
	protected MatchRowViewModelBase(ExplorerItemDtoBase item, int level) : base(item) => Level = level;
	#endregion

	#region Methods
	/// <summary>
	/// Opens the place of the row among the results of <paramref name="query" />.
	/// </summary>
	public abstract void Open(IMatchOpener opener, TextQuery query);
	#endregion
}
