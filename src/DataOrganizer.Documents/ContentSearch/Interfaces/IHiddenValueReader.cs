using DataOrganizer.Documents.ContentSearch.Dto;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Reads the hidden values that the content search has found, as its results do not hold them.
/// </summary>
public interface IHiddenValueReader
{
	#region Methods
	/// <summary>
	/// Reads the dataset of a hidden value without opening it; <c>null</c> when it is refused, which the user is told.
	/// </summary>
	Task<IStoredHiddenValue?> PrepareAsync(HiddenValueRequest request);

	/// <summary>
	/// Reads one hidden value from the stored dataset; <c>null</c> when it is refused, which the user is told.
	/// </summary>
	Task<string?> ReadAsync(HiddenValueRequest request);
	#endregion
}
