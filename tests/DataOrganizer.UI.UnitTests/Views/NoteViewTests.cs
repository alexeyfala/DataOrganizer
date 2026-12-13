using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.Views;
using Material.Icons.Avalonia;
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

		window.Close();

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

		window.Close();

		name
			.Should()
			.StartWith(label)
			.And
			.NotContain(mask);

		name.Length
			.Should()
			.BeGreaterThan(label.Length);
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
