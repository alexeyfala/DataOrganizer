using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="SearchNoteTextBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SearchNoteTextBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SearchNoteTextBehavior" />: other keys leave the note open.
	/// </summary>
	[AvaloniaTest]
	public void Another_Key_Is_Left_Alone()
	{
		// Arrange
		Setup setup = CreateSetup("needle");

		setup
			.Popup
			.Open();

		// Act
		setup
			.Window
			.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.None);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SearchNoteTextBehavior" />: the keys pressed while the focus is outside the note close it and go on to the
	/// window, and the text of the note is not asked for.
	/// </summary>
	[AvaloniaTest]
	public void ContentSearchKeys_Elsewhere_Close_The_Note_And_Go_On()
	{
		// Arrange
		List<Key> reached = [];

		List<ShowContentSearchMessage> requests = [];

		WeakReferenceMessenger
			.Default
			.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		Setup setup = CreateSetup("needle");

		setup.Window.KeyDown += (_, e) => reached.Add(e.Key);

		setup
			.Popup
			.Open();

		setup
			.Focused
			.Focus();

		// Act
		setup
			.Window
			.PressContentSearchKeys();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeFalse();

		reached
			.Should()
			.Contain(Key.F);

		requests
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SearchNoteTextBehavior" />: the keys pressed in the note close it and ask for the search once, with the text
	/// selected inside one line and its object, and go no further.
	/// </summary>
	[TestCase("a needle\nsecond", 2, 8, "needle")]
	[TestCase("a needle\nsecond", 2, 2, null)]
	[TestCase("a needle\nsecond", 2, 10, null)]
	[TestCase("a needle\rsecond", 2, 10, null)]
	[AvaloniaTest]
	public void ContentSearchKeys_In_The_Note_Show_The_Search_With_The_Selected_Text(
		string note,
		int start,
		int end,
		string? expected)
	{
		// Arrange
		List<Key> reached = [];

		List<ShowContentSearchMessage> requests = [];

		WeakReferenceMessenger
			.Default
			.Register<ShowContentSearchMessage>(this, (_, message) => requests.Add(message));

		Setup setup = CreateSetup(note);

		setup.Window.KeyDown += (_, e) => reached.Add(e.Key);

		setup
			.Popup
			.Open();

		setup
			.Text
			.Focus();

		setup.Text.SelectionStart = start;

		setup.Text.SelectionEnd = end;

		// Act
		setup
			.Window
			.PressContentSearchKeys();

		WeakReferenceMessenger
			.Default
			.UnregisterAll(this);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeFalse();

		reached
			.Should()
			.NotContain(Key.F);

		requests
			.Should()
			.Equal(new ShowContentSearchMessage(expected is null ? null : new SelectedText(expected, setup.ObjectId)));
	}

	/// <summary>
	/// <see cref="SearchNoteTextBehavior" />: a note inside another popup, as in the favorites, closes on the keys that the
	/// window takes past that popup, which stays open.
	/// </summary>
	[AvaloniaTest]
	public void ContentSearchKeys_In_The_Window_Close_A_Note_Inside_Another_Popup()
	{
		// Arrange
		TextBox focused = new();

		Popup note = new() { Child = new SelectableTextBlock() };

		Popup outer = new()
		{
			Child = new StackPanel
			{
				Children = { note }
			}
		};

		Window window = HeadlessWindow.Show(new StackPanel
		{
			Children = { focused, outer }
		});

		new SearchNoteTextBehavior().Attach(note);

		HeadlessWindow.OpenNativePopup(outer);

		HeadlessWindow.OpenNativePopup(note);

		focused.Focus();

		bool wasOpen = note.IsOpen;

		// Act
		window.PressContentSearchKeys();

		// Assert
		wasOpen
			.Should()
			.BeTrue();

		note.IsOpen
			.Should()
			.BeFalse();

		outer.IsOpen
			.Should()
			.BeTrue();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds an input and the closed popup of a note in a shown window, the popup carrying the behavior.
	/// </summary>
	private static Setup CreateSetup(string note)
	{
		TextBox focused = new();

		SelectableTextBlock text = new() { Text = note };

		Popup popup = new() { Child = text };

		Window window = HeadlessWindow.Show(new StackPanel
		{
			Children = { focused, popup }
		});

		SearchNoteTextBehavior behavior = new()
		{
			ObjectId = Guid.NewGuid(),
			TextBlock = text
		};

		behavior.Attach(popup);

		return new()
		{
			Focused = focused,
			ObjectId = behavior.ObjectId,
			Popup = popup,
			Text = text,
			Window = window
		};
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// An input and the popup of a note in a shown window, the popup carrying the behavior.
	/// </summary>
	private sealed record Setup
	{
		#region Properties
		/// <summary>
		/// Input next to the popup.
		/// </summary>
		public required TextBox Focused { get; init; }

		/// <summary>
		/// Identifier given to the behavior.
		/// </summary>
		public required Guid? ObjectId { get; init; }

		/// <summary>
		/// Popup that carries the behavior.
		/// </summary>
		public required Popup Popup { get; init; }

		/// <summary>
		/// Text of the note inside the popup.
		/// </summary>
		public required SelectableTextBlock Text { get; init; }

		/// <summary>
		/// Window that holds the input and the popup.
		/// </summary>
		public required Window Window { get; init; }
		#endregion
	}
	#endregion
}
