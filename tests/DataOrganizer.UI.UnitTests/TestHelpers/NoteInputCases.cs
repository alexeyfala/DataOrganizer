using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Cases of the inputs inside an open note for the tests of the places that show notes.
/// </summary>
internal static class NoteInputCases
{
	#region Properties
	/// <summary>
	/// Every input inside an open note, each with the number of times it opens the menu of the note text: twice for a second
	/// right click, which closes the menu the first one opened and opens it at its own place.
	/// </summary>
	public static IEnumerable<TestCaseData> All
	{
		get
		{
			yield return new TestCaseData(NoteInput.DoubleClickOnText, 0);

			yield return new TestCaseData(NoteInput.DownKeyOnText, 0);

			yield return new TestCaseData(NoteInput.LeftDragFromText, 0);

			yield return new TestCaseData(NoteInput.MenuKeyOnClose, 0);

			yield return new TestCaseData(NoteInput.RightClickBesideText, 1);

			yield return new TestCaseData(NoteInput.RightClickOnHeader, 0);

			yield return new TestCaseData(NoteInput.RightClickOnText, 1);

			yield return new TestCaseData(NoteInput.SecondRightClickOnText, 2);
		}
	}
	#endregion
}
