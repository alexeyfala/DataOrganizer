using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.Views;
using Material.Icons.Avalonia;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="NoteView" /> type.
/// </summary>
[TestFixture]
internal sealed class NoteViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="NoteView" />: a click outside an open note closes the note and still reaches the place it falls on, as in
	/// the menus.
	/// </summary>
	[AvaloniaTest]
	public void Click_Outside_An_Open_Note_Closes_It_And_Reaches_The_Place_Under_It()
	{
		// Arrange
		int clicks = 0;

		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			VerticalAlignment = VerticalAlignment.Top
		};

		// The button lies in the opposite corner, away from the note that opens below the icon.
		Button button = new()
		{
			Content = "Button",
			HorizontalAlignment = HorizontalAlignment.Right,
			VerticalAlignment = VerticalAlignment.Bottom
		};

		button.Click += (_, _) => clicks++;

		Window window = new()
		{
			Content = new Grid
			{
				Children =
				{
					sut,
					button
				}
			}
		};

		window.Show();

		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Click(button);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.IsNoteOpen
			.Should()
			.BeFalse();

		clicks
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="NoteView.ObjectId" />: the keys of the content search close an open note and ask for the search with the
	/// selected text, a link in it as its address, and the object of the note, whichever way the text was selected.
	/// </summary>
	[AvaloniaTest]
	public void ContentSearchKeys_In_An_Open_Note_Search_For_The_Selected_Text([Values] bool isBackward)
	{
		// Arrange
		Guid objectId = Guid.NewGuid();

		List<ShowContentSearchMessage> requests = [];

		WeakReferenceMessenger
			.Default
			.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		NoteView sut = new()
		{
			Note = "see https://a.b now",
			ObjectId = objectId
		};

		Window window = HeadlessWindow.Show(sut);

		sut.OpenNote();

		SelectableTextBlock text = sut.GetNoteText();

		text.Focus();

		// The text before the link and the link take five positions.
		text.SelectionStart = isBackward ? 5 : 2;

		text.SelectionEnd = isBackward ? 2 : 5;

		// Act
		window.PressContentSearchKeys();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		requests
			.Should()
			.Equal(new ShowContentSearchMessage(new SelectedText("e https://a.b", objectId)));

		sut.IsNoteOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NoteView" />: a menu request that the host of the popup raises outside its content, as the light dismiss
	/// layer of a menu open in the note does, opens no menu of the element the note belongs to.
	/// </summary>
	[AvaloniaTest]
	public void ContextRequest_From_The_Host_Of_The_Popup_Opens_No_Menu_Of_The_Owner()
	{
		// Arrange
		Flyout ownerMenu = new()
		{
			Content = new TextBlock
			{
				Text = "Item"
			}
		};

		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			VerticalAlignment = VerticalAlignment.Top
		};

		// The note belongs to an element with a menu of its own, as a row of the tree or of a dataset.
		HeadlessWindow.Show(new Border
		{
			Child = sut,
			ContextFlyout = ownerMenu
		});

		sut.OpenNote();

		OverlayPopupHost host = sut
			.GetNoteText()
			.GetVisualAncestors()
			.OfType<OverlayPopupHost>()
			.Single();

		// Act
		host.RaiseEvent(new ContextRequestedEventArgs());

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpen = ownerMenu.IsOpen;

		// Assert
		isOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NoteView.IsLocked" />: a note open when its object is locked closes and its plain text is dropped.
	/// </summary>
	[AvaloniaTest]
	public void IsLocked_Closes_An_Open_Note()
	{
		// Arrange
		NoteView sut = new()
		{
			Note = "Note"
		};

		HeadlessWindow.Show(sut);

		sut.OpenNote();

		Popup popup = sut
			.GetLogicalDescendants()
			.OfType<Popup>()
			.Single();

		// Act
		sut.IsLocked = true;

		Dispatcher
			.UIThread
			.RunJobs();

		bool isOpen = popup.IsOpen;

		string? displayedNote = sut.DisplayedNote;

		// Assert
		isOpen
			.Should()
			.BeFalse();

		displayedNote
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NoteView.IsLocked" />: the icon of the note shows to UI Automation as an image of the same name, locked or
	/// not, so a locked note is not taken for the lock of its object.
	/// </summary>
	[AvaloniaTest]
	public void IsLocked_Keeps_The_Name_Of_The_Note_Image()
	{
		// Arrange
		NoteView locked = new()
		{
			IsLocked = true
		};

		NoteView readable = new()
		{
			IsLocked = false
		};

		Window window = new()
		{
			Content = new StackPanel
			{
				Children =
				{
					locked,
					readable
				}
			}
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		MaterialIcon lockedIcon = locked
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.Single(static x => x.IsEffectivelyVisible);

		MaterialIcon readableIcon = readable
			.GetVisualDescendants()
			.OfType<MaterialIcon>()
			.Single(static x => x.IsEffectivelyVisible);

		// Act
		AutomationPeer lockedPeer = ControlAutomationPeer.CreatePeerForElement(lockedIcon);

		AutomationPeer readablePeer = ControlAutomationPeer.CreatePeerForElement(readableIcon);

		// Assert
		lockedPeer.GetAutomationControlType()
			.Should()
			.Be(AutomationControlType.Image);

		readablePeer.GetAutomationControlType()
			.Should()
			.Be(AutomationControlType.Image);

		lockedPeer.GetName()
			.Should()
			.NotBeNullOrEmpty()
			.And
			.Be(readablePeer.GetName());
	}

	/// <summary>
	/// <see cref="NoteView.IsNoteOpen" />: a note open when the view leaves the tree is closed, so it does not open
	/// again when the view comes back.
	/// </summary>
	[AvaloniaTest]
	public void IsNoteOpen_Turns_Off_When_The_View_Leaves_The_Tree()
	{
		// Arrange
		NoteView sut = new()
		{
			Note = "Note"
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		Popup popup = sut
			.GetLogicalDescendants()
			.OfType<Popup>()
			.Single();

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = sut;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.IsNoteOpen
			.Should()
			.BeFalse();

		popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NoteView.IsSensitive" />: the declaration reaches the behavior that writes the copy.
	/// </summary>
	[AvaloniaTest]
	public void IsSensitive_Reaches_The_Copy_Behavior([Values] bool isSensitive)
	{
		// Arrange
		NoteView view = new()
		{
			IsSensitive = isSensitive
		};

		// Act
		SensitiveCopyBehavior behavior = GetCopyBehavior(view);

		// Assert
		behavior.IsSensitive
			.Should()
			.Be(isSensitive);
	}

	/// <summary>
	/// <see cref="NoteView" />: a note open over an inactive window closes once the pointer has left the window.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_An_Inactive_Window_Closes_An_Open_Note()
	{
		// Arrange
		FakeTimeProvider time = new();

		NoteView sut = new()
		{
			Note = "Note"
		};

		Window window = HeadlessWindow.Show(sut);

		Popup popup = sut
			.GetLogicalDescendants()
			.OfType<Popup>()
			.Single();

		ClosePopupOnPointerLeaveBehavior behavior = Interaction
			.GetBehaviors(popup)
			.OfType<ClosePopupOnPointerLeaveBehavior>()
			.Single();

		behavior.RunTimer = time.Run;

		HeadlessWindow.Deactivate(window);

		sut.OpenNote();

		window.MouseMove(new(5.0, 5.0));

		// Act
		window.MouseMove(new(-5.0, -5.0));

		time.Advance(TimeSpan.FromSeconds(1.0));

		// Assert
		sut.IsNoteOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NoteView.NoteItem" />: a note open when the view is given another object closes and its plain text is
	/// dropped.
	/// </summary>
	[AvaloniaTest]
	public void NoteItem_Closes_An_Open_Note()
	{
		// Arrange
		NoteView sut = new()
		{
			Note = "Note",
			NoteItem = ItemDtoFactory.CreateFolderDto()
		};

		HeadlessWindow.Show(sut);

		sut.OpenNote();

		bool wasOpen = sut.IsNoteOpen;

		// Act
		sut.NoteItem = ItemDtoFactory.CreateFolderDto();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		sut.IsNoteOpen
			.Should()
			.BeFalse();

		sut.DisplayedNote
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NoteView.NoteName" />: a header of a note too long for the popup is cut with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void NoteName_Is_Cut_With_An_Ellipsis()
	{
		// Arrange
		const string noteName = "Name";

		string header = NoteHeaderBuilder.Build(noteName);

		NoteView sut = new()
		{
			Note = "Note",
			NoteName = noteName
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		// Act
		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextTrimming trimming = sut
			.GetLogicalDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == header)
			.TextTrimming;

		trimming
			.Should()
			.Be(TextTrimming.CharacterEllipsis);
	}

	/// <summary>
	/// <see cref="NoteView.NoteName" />: the header of a note named by the mask of a hidden value shows the mask and names
	/// it for UI Automation by words, keeping the rest of the header.
	/// </summary>
	[AvaloniaTest]
	public void NoteName_Names_The_Mask_Of_A_Hidden_Value_By_Words()
	{
		// Arrange
		string mask = SecretMask.Apply(RandomString.Create(10), isHidden: true)!;

		string header = NoteHeaderBuilder.Build(mask);

		string label = NoteHeaderBuilder.Build(null);

		NoteView sut = new()
		{
			Note = "Note"
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		// Act
		sut.NoteName = mask;

		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextBlock shown = sut
			.GetLogicalDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == header);

		string name = ControlAutomationPeer
			.CreatePeerForElement(shown)
			.GetName();

		name
			.Should()
			.StartWith(label)
			.And
			.NotContain(mask);

		name.Length
			.Should()
			.BeGreaterThan(label.Length);
	}

	/// <summary>
	/// <see cref="NoteView.NoteOwner" />: a note open when the view is given another owner with the same note closes and its
	/// plain text is dropped.
	/// </summary>
	[AvaloniaTest]
	public void NoteOwner_Closes_An_Open_Note()
	{
		// Arrange
		NoteView sut = new()
		{
			Note = "Note",
			NoteOwner = new object()
		};

		HeadlessWindow.Show(sut);

		sut.OpenNote();

		bool wasOpen = sut.IsNoteOpen;

		// Act
		sut.NoteOwner = new object();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		sut.IsNoteOpen
			.Should()
			.BeFalse();

		sut.DisplayedNote
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NoteView" />: a press inside a note open over an inactive window activates the window, so the keys reach
	/// it.
	/// </summary>
	[AvaloniaTest]
	public void Press_Inside_An_Open_Note_Activates_The_Window()
	{
		// Arrange
		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			VerticalAlignment = VerticalAlignment.Top
		};

		Window window = HeadlessWindow.Show(sut);

		HeadlessWindow.Deactivate(window);

		sut.OpenNote();

		// Act
		window.Click(sut.GetNoteText());

		// Assert
		window.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="NoteView" />: a right click inside the text of an open note, past the end of its line, opens the menu of
	/// the text.
	/// </summary>
	[AvaloniaTest]
	public void RightClick_Beside_The_Note_Text_Opens_The_Menu_Of_The_Text()
	{
		// Arrange
		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			NoteName = "Name of the note",
			VerticalAlignment = VerticalAlignment.Top
		};

		Window window = HeadlessWindow.Show(sut);

		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		// The header is wider than the note, so the text reaches far past the end of its only line.
		SelectableTextBlock text = sut.FindControl<SelectableTextBlock>("NoteText")!;

		Point beside = text
			.TranslatePoint(new(text.Bounds.Width - 2.0, text.Bounds.Height / 2.0), window)!
			.Value;

		// Act
		window.Click(beside, MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		FlyoutBase menu = text.ContextFlyout!;

		bool isOpen = menu.IsOpen;

		Control? target = menu.Target;

		isOpen
			.Should()
			.BeTrue();

		target
			.Should()
			.BeSameAs(text);
	}

	/// <summary>
	/// <see cref="NoteView" />: a right click on the header of an open note opens no menu of the element the note belongs
	/// to.
	/// </summary>
	[AvaloniaTest]
	public void RightClick_On_The_Header_Of_A_Note_Opens_No_Menu_Of_The_Owner()
	{
		// Arrange
		const string noteName = "Name";

		string header = NoteHeaderBuilder.Build(noteName);

		Flyout ownerMenu = new()
		{
			Content = new TextBlock
			{
				Text = "Item"
			}
		};

		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			NoteName = noteName,
			VerticalAlignment = VerticalAlignment.Top
		};

		// The note belongs to an element with a menu of its own, as a row of the tree or of a dataset.
		Window window = HeadlessWindow.Show(new Border
		{
			Child = sut,
			ContextFlyout = ownerMenu
		});

		sut
			.NotePointerEnteredCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		TextBlock headerText = sut
			.GetLogicalDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == header);

		// Act
		window.Click(window.CenterOf(headerText), MouseButton.Right);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		ownerMenu.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="NoteView.ShowPlace" />: a locked note stays closed, and its text is not read.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlace_Leaves_A_Locked_Note_Closed()
	{
		// Arrange
		NoteView sut = new()
		{
			IsLocked = true,
			Note = "needle"
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ShowPlace(new(0, 6));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.IsNoteOpen
			.Should()
			.BeFalse();

		sut.DisplayedNote
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="NoteView.ShowPlace" />: the place is forgotten with the popup, so the next opening shows the note from its
	/// start.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlace_Leaves_No_Place_For_The_Next_Opening()
	{
		// Arrange
		string start = string.Concat(Enumerable.Repeat("line\n", 100));

		NoteView sut = new()
		{
			Note = $"{start}needle"
		};

		HeadlessWindow.Show(sut);

		sut.ShowPlace(new(start.Length, 6));

		Dispatcher
			.UIThread
			.RunJobs();

		sut.IsNoteOpen = false;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.OpenNote();

		// Assert
		sut.GetNoteText().FindAncestorOfType<ScrollViewer>()!.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="NoteView.ShowPlace" />: the note opens with the piece selected, a link before it counted as it is shown, and
	/// scrolled into view, and its text takes the focus.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlace_Selects_The_Piece_And_Brings_It_Into_View()
	{
		// Arrange
		string lines = string.Concat(Enumerable.Repeat("line\n", 100));

		string start = $"https://example.org/path\n{lines}";

		NoteView sut = new()
		{
			Note = $"{start}needle\n{lines}"
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ShowPlace(new(start.Length, 6));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		SelectableTextBlock text = sut.GetNoteText();

		ScrollViewer scroller = text.FindAncestorOfType<ScrollViewer>()!;

		Rect place = text
			.TextLayout
			.HitTestTextPosition(text.SelectionStart);

		sut.IsNoteOpen
			.Should()
			.BeTrue();

		text.SelectedText
			.Should()
			.Be("needle");

		text.IsFocused
			.Should()
			.BeTrue();

		text.TranslatePoint(place.Center, scroller)!.Value.Y
			.Should()
			.BeApproximately(scroller.Viewport.Height / 2.0, 1.0);
	}

	/// <summary>
	/// <see cref="NoteView" />: the wheel over the text of a long note scrolls the text.
	/// </summary>
	[AvaloniaTest]
	public void Wheel_In_A_Long_Note_Scrolls_Its_Text()
	{
		// Arrange
		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = string.Concat(Enumerable.Repeat("line\n", 100)),
			VerticalAlignment = VerticalAlignment.Top
		};

		Window window = HeadlessWindow.Show(sut);

		sut.OpenNote();

		ScrollViewer scroller = sut
			.GetNoteText()
			.FindAncestorOfType<ScrollViewer>()!;

		// Act
		window.MouseWheel(window.CenterOf(scroller), new(0.0, -1.0));

		// Assert
		scroller.Offset.Y
			.Should()
			.BeGreaterThan(0.0);
	}

	/// <summary>
	/// <see cref="NoteView" />: the wheel over the header of an open note scrolls nothing around the element the note
	/// belongs to.
	/// </summary>
	[AvaloniaTest]
	public void Wheel_On_The_Header_Of_A_Note_Scrolls_Nothing_Around_The_Owner()
	{
		// Arrange
		NoteView sut = new()
		{
			HorizontalAlignment = HorizontalAlignment.Left,
			Note = "Note",
			NoteName = "Name",
			VerticalAlignment = VerticalAlignment.Top
		};

		// The note belongs to an element of a list that scrolls, as a row of the tree or of a dataset.
		ScrollViewer owner = new()
		{
			Content = new Border
			{
				Child = sut,
				Height = 2000.0
			}
		};

		Window window = HeadlessWindow.Show(owner);

		sut.OpenNote();

		NamedTextBlock header = sut
			.GetLogicalDescendants()
			.OfType<NamedTextBlock>()
			.Single();

		// Act
		window.MouseWheel(window.CenterOf(header), new(0.0, -1.0));

		// Assert
		owner.Offset.Y
			.Should()
			.Be(0.0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the behavior attached to the text block of the note popup.
	/// </summary>
	private static SensitiveCopyBehavior GetCopyBehavior(NoteView view)
	{
		SelectableTextBlock textBlock = view.FindControl<SelectableTextBlock>("NoteText")!;

		return Interaction
			.GetBehaviors(textBlock)
			.OfType<SensitiveCopyBehavior>()
			.Single();
	}
	#endregion
}
