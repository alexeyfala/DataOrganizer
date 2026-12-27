namespace DataOrganizer.Documents.ContentSearch.Enums;

/// <summary>
/// How far a content search has come.
/// </summary>
public enum ContentSearchState
{
	/// <summary>
	/// The search goes on.
	/// </summary>
	Running,

	/// <summary>
	/// Every object was looked at.
	/// </summary>
	Completed,

	/// <summary>
	/// The search ended at the limit of matches.
	/// </summary>
	LimitReached,

	/// <summary>
	/// The search was stopped before its end.
	/// </summary>
	Cancelled
}
