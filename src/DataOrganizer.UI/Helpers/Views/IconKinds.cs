using Material.Icons;

namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Single source of truth for the icons of the objects of the tree and of what they hold.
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
	/// Icon of a group of records of a dataset.
	/// </summary>
	public const MaterialIconKind Group = MaterialIconKind.FormatListGroup;

	/// <summary>
	/// Icon of a record with a key and a value.
	/// </summary>
	public const MaterialIconKind KeyValue = MaterialIconKind.KeyVariant;

	/// <summary>
	/// Icon of a note.
	/// </summary>
	public const MaterialIconKind Note = MaterialIconKind.NoteTextOutline;

	/// <summary>
	/// Icon of a line of the text of a file.
	/// </summary>
	public const MaterialIconKind TextLine = MaterialIconKind.Text;

	/// <summary>
	/// Icon of a record with a value alone.
	/// </summary>
	public const MaterialIconKind Value = MaterialIconKind.Alphabetical;
	#endregion
}
