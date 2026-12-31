using System;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// A hidden value found by the content search, read from the database but not opened yet; once disposed, it is forgotten.
/// </summary>
public interface IStoredHiddenValue : IDisposable
{
	#region Methods
	/// <summary>
	/// Opens the value at the first call and keeps it for the next ones; <c>null</c> when it is refused, which the user is told
	/// once, or when the contents of the dataset are hidden meanwhile.
	/// </summary>
	string? Open();
	#endregion
}
