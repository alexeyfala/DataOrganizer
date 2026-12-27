using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Xaml.Interactivity;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.Views;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="SelectedTextReplyBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SelectedTextReplyBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SelectedTextReplyBehavior" />: an editor taken out of the window, as that of a tab out of view, no longer
	/// takes the request.
	/// </summary>
	[AvaloniaTest]
	public void OnDetachedFromVisualTree_Unregisters_The_Behavior()
	{
		// Arrange
		DocumentEditorView editor = new();

		SelectedTextReplyBehavior sut = new();

		Interaction
			.GetBehaviors(editor)
			.Add(sut);

		Window window = HeadlessWindow.Show(editor);

		bool wasRegistered = WeakReferenceMessenger
			.Default
			.IsRegistered<SelectedTextMessage>(sut);

		// Act
		window.Content = null;

		// Assert
		wasRegistered
			.Should()
			.BeTrue();

		WeakReferenceMessenger.Default.IsRegistered<SelectedTextMessage>(sut)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SelectedTextReplyBehavior.Receive" />: a request for the text of another window gets no reply.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Gives_No_Reply_For_Another_Window()
	{
		// Arrange
		DocumentEditorView editor = new()
		{
			Document = new TextDocument("first")
		};

		Interaction
			.GetBehaviors(editor)
			.Add(new SelectedTextReplyBehavior { Source = SelectedTextSource.Notepad });

		Window window = HeadlessWindow.Show(editor);

		editor
			.Editor
			.PrimaryEditor
			.Select(0, 5);

		// Act
		SelectedTextMessage message = WeakReferenceMessenger
			.Default
			.Send(new SelectedTextMessage(SelectedTextSource.Editor));

		window.Close();

		// Assert
		message.HasReceivedResponse
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SelectedTextReplyBehavior.Receive" />: no selection and one over several lines get no reply.
	/// </summary>
	[TestCase(0, TestName = "{m}(No selection)")]
	[TestCase(10, TestName = "{m}(Two lines)")]
	[AvaloniaTest]
	public void Receive_Gives_No_Reply_Without_A_Selection_Inside_One_Line(int length)
	{
		// Arrange
		DocumentEditorView editor = new()
		{
			Document = new TextDocument("first\nsecond")
		};

		Interaction
			.GetBehaviors(editor)
			.Add(new SelectedTextReplyBehavior { Source = SelectedTextSource.Editor });

		Window window = HeadlessWindow.Show(editor);

		editor
			.Editor
			.PrimaryEditor
			.Select(0, length);

		// Act
		SelectedTextMessage message = WeakReferenceMessenger
			.Default
			.Send(new SelectedTextMessage(SelectedTextSource.Editor));

		window.Close();

		// Assert
		message.HasReceivedResponse
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="SelectedTextReplyBehavior.Receive" />: in a split editor the half focused last replies.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Replies_With_The_Selection_Of_The_Active_Half()
	{
		// Arrange
		DocumentEditorView editor = new()
		{
			Document = new TextDocument("first\nsecond"),
			IsSplit = true
		};

		Interaction
			.GetBehaviors(editor)
			.Add(new SelectedTextReplyBehavior { Source = SelectedTextSource.Editor });

		Window window = HeadlessWindow.Show(editor);

		editor
			.Editor
			.PrimaryEditor
			.Select(0, 5);

		editor
			.Editor
			.FindSecondaryEditor()!
			.Select(6, 6);

		editor
			.Editor
			.FindSecondaryEditor()!
			.TextArea
			.Focus();

		// Act
		SelectedTextMessage message = WeakReferenceMessenger
			.Default
			.Send(new SelectedTextMessage(SelectedTextSource.Editor));

		window.Close();

		// Assert
		message.Response
			.Should()
			.Be("second");
	}
	#endregion
}
