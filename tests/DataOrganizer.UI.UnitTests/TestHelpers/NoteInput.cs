namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// An input a user gives inside an open note.
/// </summary>
internal enum NoteInput
{
	/// <summary>
	/// A double click on a letter of the note.
	/// </summary>
	DoubleClickOnText,

	/// <summary>
	/// The Down key with the focus on the text of the note.
	/// </summary>
	DownKeyOnText,

	/// <summary>
	/// A press of the left button on a letter of the note, moved far away before the release.
	/// </summary>
	LeftDragFromText,

	/// <summary>
	/// The menu key with the focus on the close button of the note: the key of a context menu that the headless platform
	/// knows, where Windows takes Shift+F10 too.
	/// </summary>
	MenuKeyOnClose,

	/// <summary>
	/// A right click inside the text of the note, past the end of its line.
	/// </summary>
	RightClickBesideText,

	/// <summary>
	/// A right click on the header of the note.
	/// </summary>
	RightClickOnHeader,

	/// <summary>
	/// A right click on a letter of the note.
	/// </summary>
	RightClickOnText,

	/// <summary>
	/// A right click past the end of a line of the note, then a right click on the text away from the menu of the text that
	/// the first one opened.
	/// </summary>
	SecondRightClickOnText
}
