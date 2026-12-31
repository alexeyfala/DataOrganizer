using DataOrganizer.Documents.ContentSearch.Interfaces;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Interfaces;

/// <summary>
/// Source of the hidden values that their rows do not hold.
/// </summary>
internal interface IHiddenValueSource
{
	#region Methods
	/// <summary>
	/// Reads the hidden value of <paramref name="row" /> without opening it; <c>null</c> when the row hides none or the value is
	/// refused, which the user is told.
	/// </summary>
	Task<IStoredHiddenValue?> PrepareAsync(object? row);
	#endregion
}
