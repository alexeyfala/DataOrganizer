namespace DataOrganizer.Documents.ContentSearch.Enums;

/// <summary>
/// What came of the search in one object.
/// </summary>
public enum ObjectSearchStatus
{
	/// <summary>
	/// The contents were searched; contents without text hold no match.
	/// </summary>
	Searched,

	/// <summary>
	/// The contents stay encrypted.
	/// </summary>
	Closed,

	/// <summary>
	/// The contents could not be read.
	/// </summary>
	Unreadable
}
