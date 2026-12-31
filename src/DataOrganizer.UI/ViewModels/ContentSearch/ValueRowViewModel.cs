using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a found record with a value alone.
/// </summary>
internal sealed class ValueRowViewModel : RecordRowViewModelBase
{
	#region Properties
	/// <inheritdoc />
	public override string Name => NamedValue ?? string.Empty;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ValueRowViewModel" /> class.
	/// </summary>
	public ValueRowViewModel(
		ExplorerItemDtoBase item,
		RecordMatch match,
		TextQuery query) : base(
			item,
			match,
			query)
	{
	}
	#endregion
}
