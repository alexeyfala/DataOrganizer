using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Hierarchy.Dto;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row of a found record with a key and a value.
/// </summary>
internal sealed class KeyValueRowViewModel : RecordRowViewModelBase
{
	#region Properties
	/// <inheritdoc />
	public override string Name => $"{Key} {NamedValue}";
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="KeyValueRowViewModel" /> class.
	/// </summary>
	public KeyValueRowViewModel(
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
