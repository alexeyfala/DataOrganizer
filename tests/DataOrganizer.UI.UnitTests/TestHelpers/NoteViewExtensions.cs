using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Views;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.TestHelpers;

/// <summary>
/// Opens the note of a <see cref="NoteView" /> and gives input inside it, as a user does.
/// </summary>
internal static class NoteViewExtensions
{
	#region Data
	/// <summary>
	/// How far a drag that starts inside a note goes.
	/// </summary>
	private static readonly Point DragDistance = new(0.0, 200.0);
	#endregion

	#region Methods
	/// <summary>
	/// Returns the text of the note.
	/// </summary>
	public static SelectableTextBlock GetNoteText(this NoteView note) => note.FindControl<SelectableTextBlock>("NoteText")!;

	/// <summary>
	/// Gives an input inside the open note of the view, lets the dispatcher settle and returns how many times the menu of
	/// the note text opened meanwhile.
	/// </summary>
	/// <remarks>
	/// The note must be shorter than its header, so that its text reaches past the end of its line.
	/// </remarks>
	public static int Give(this NoteView note, NoteInput input)
	{
		SelectableTextBlock text = note.GetNoteText();

		int openings = 0;

		// The menu of every text is one flyout of the application, so the count stops with the input.
		FlyoutBase textMenu = text.ContextFlyout!;

		textMenu.Opened += TextMenu_Opened;

		try
		{
			GiveCore(note, text, input);
		}
		finally
		{
			textMenu.Opened -= TextMenu_Opened;
		}

		return openings;

		void TextMenu_Opened(object? sender, EventArgs e) => openings++;
	}

	/// <summary>
	/// Opens the note as a pause of the pointer over its icon does.
	/// </summary>
	public static void OpenNote(this NoteView note)
	{
		note
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gives an input inside the open note of the view and lets the dispatcher settle.
	/// </summary>
	private static void GiveCore(
		NoteView note,
		SelectableTextBlock text,
		NoteInput input)
	{
		TopLevel root = TopLevel.GetTopLevel(text)!;

		Point onText = text
			.TranslatePoint(new(4.0, text.Bounds.Height / 2.0), root)!
			.Value;

		Point besideText = text
			.TranslatePoint(new(text.Bounds.Width - 4.0, text.Bounds.Height / 2.0), root)!
			.Value;

		Point textTop = text
			.TranslatePoint(new(4.0, 1.0), root)!
			.Value;

		switch (input)
		{
			case NoteInput.DoubleClickOnText:
				root.Click(onText);

				root.Click(onText);
				break;

			case NoteInput.DownKeyOnText:
				text.Focus();

				root.KeyPressQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);

				root.KeyReleaseQwerty(PhysicalKey.ArrowDown, RawInputModifiers.None);
				break;

			case NoteInput.LeftDragFromText:
				root.Drag(onText, onText + DragDistance);
				break;

			case NoteInput.MenuKeyOnClose:
				note
					.GetLogicalDescendants()
					.OfType<ToggleButton>()
					.Single()
					.Focus();

				root.KeyPressQwerty(PhysicalKey.ContextMenu, RawInputModifiers.None);

				root.KeyReleaseQwerty(PhysicalKey.ContextMenu, RawInputModifiers.None);
				break;

			case NoteInput.RightClickBesideText:
				root.Click(besideText, MouseButton.Right);
				break;

			case NoteInput.RightClickOnHeader:
				NamedTextBlock header = note
					.GetLogicalDescendants()
					.OfType<NamedTextBlock>()
					.Single();

				root.Click(root.CenterOf(header), MouseButton.Right);
				break;

			case NoteInput.RightClickOnText:
				root.Click(onText, MouseButton.Right);
				break;

			// The menu of the text opens below the first click, shifted to the left where the window is narrow, so the second
			// click goes above it to land on the note, not on the menu.
			case NoteInput.SecondRightClickOnText:
				root.Click(besideText, MouseButton.Right);

				Dispatcher
					.UIThread
					.RunJobs();

				root.Click(textTop, MouseButton.Right);
				break;

			default:
				throw new ArgumentOutOfRangeException(nameof(input), input, null);
		}

		Dispatcher
			.UIThread
			.RunJobs();
	}
	#endregion
}
