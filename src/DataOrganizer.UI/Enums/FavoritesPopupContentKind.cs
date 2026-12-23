namespace DataOrganizer.UI.Enums;

/// <summary>
/// The content of the popup in the favorites window.
/// </summary>
internal enum FavoritesPopupContentKind
{
	/// <summary>
	/// The popup is closed.
	/// </summary>
	None,

	/// <summary>
	/// The contents copied to the clipboard.
	/// </summary>
	CopyHistory,

	/// <summary>
	/// The favorite files.
	/// </summary>
	Favorites
}
