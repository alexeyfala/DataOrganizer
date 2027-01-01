using Material.Icons;

namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Single source of truth for the icons of the objects of the tree and of their notes.
/// </summary>
internal static class IconKinds
{
	#region Data
	/// <summary>
	/// Icon of a dataset.
	/// </summary>
	public const MaterialIconKind Dataset = MaterialIconKind.ViewSplitHorizontal;

	/// <summary>
	/// Icon of a file.
	/// </summary>
	public const MaterialIconKind File = MaterialIconKind.FileOutline;

	/// <summary>
	/// Icon of a folder.
	/// </summary>
	public const MaterialIconKind Folder = MaterialIconKind.Folder;

	/// <summary>
	/// Icon of a note.
	/// </summary>
	public const MaterialIconKind Note = MaterialIconKind.NoteTextOutline;
	#endregion
}
