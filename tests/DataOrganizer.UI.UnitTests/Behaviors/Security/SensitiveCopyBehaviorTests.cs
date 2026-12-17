using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Interactivity;
using AwesomeAssertions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Security;
using NSubstitute;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Behaviors.Security;

/// <summary>
/// Tests of <see cref="SensitiveCopyBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SensitiveCopyBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: ordinary text keeps the built-in copy.
	/// </summary>
	[AvaloniaTest]
	public async Task Copy_Leaves_An_Ordinary_Control_Alone()
	{
		// Arrange
		string text = RandomString.Create(16);

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = false,
			Writer = writer
		};

		sut.Attach(input);

		RoutedEventArgs args = new(TextBox.CopyingToClipboardEvent);

		// Act
		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeFalse();

		await writer
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: without a selection there is nothing to write.
	/// </summary>
	[AvaloniaTest]
	public async Task Copy_Leaves_An_Unselected_Text_Alone()
	{
		// Arrange
		string text = RandomString.Create(16);

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(input);

		input.ClearSelection();

		RoutedEventArgs args = new(TextBox.CopyingToClipboardEvent);

		// Act
		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeFalse();

		await writer
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: the copy of a text block is written with the markers.
	/// </summary>
	[AvaloniaTest]
	public async Task Copy_Writes_The_Selection_Of_A_Text_Block()
	{
		// Arrange
		string text = RandomString.Create(16);

		SelectableTextBlock textBlock = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(textBlock);

		// Act
		textBlock.Copy();

		// Assert
		await writer
			.Received(1)
			.WriteTextAsync(text, isSensitive: true);
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: the copy of a text box is written with the markers.
	/// </summary>
	[AvaloniaTest]
	public async Task Copy_Writes_The_Selection_Of_A_Text_Box()
	{
		// Arrange
		string text = RandomString.Create(16);

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(input);

		RoutedEventArgs args = new(TextBox.CopyingToClipboardEvent);

		// Act
		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeTrue();

		await writer
			.Received(1)
			.WriteTextAsync(text, isSensitive: true);
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: a cut the clipboard refused leaves the selection in place, as the
	/// built-in cut does.
	/// </summary>
	[AvaloniaTest]
	public async Task Cut_Keeps_The_Selection_The_Clipboard_Refused()
	{
		// Arrange
		const string text = "abcdef";

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		// The refusal is the scenario, though it is the default answer of the double.
		writer
			.WriteTextAsync("abc", isSensitive: true)
			.Returns(false);

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(input);

		input.SelectionEnd = 3;

		RoutedEventArgs args = new(TextBox.CuttingToClipboardEvent);

		// Act
		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeTrue();

		input.Text
			.Should()
			.Be(text);

		await writer
			.Received(1)
			.WriteTextAsync("abc", isSensitive: true);
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.IsSensitive" />: the cut writes the selection and removes it once the clipboard
	/// took it.
	/// </summary>
	[AvaloniaTest]
	public async Task Cut_Removes_The_Written_Selection()
	{
		// Arrange
		const string text = "abcdef";

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		writer
			.WriteTextAsync("abc", isSensitive: true)
			.Returns(true);

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(input);

		input.SelectionEnd = 3;

		RoutedEventArgs args = new(TextBox.CuttingToClipboardEvent);

		// Act
		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeTrue();

		input.Text
			.Should()
			.Be("def");

		await writer
			.Received(1)
			.WriteTextAsync("abc", isSensitive: true);
	}

	/// <summary>
	/// <see cref="SensitiveCopyBehavior.OnDetaching" />: a detached behavior leaves the control as it found it.
	/// </summary>
	[AvaloniaTest]
	public async Task Detaching_Stops_The_Interception()
	{
		// Arrange
		string text = RandomString.Create(16);

		TextBox input = new()
		{
			Text = text,
			SelectionStart = 0,
			SelectionEnd = text.Length
		};

		IClipboardTextWriter writer = Substitute.For<IClipboardTextWriter>();

		SensitiveCopyBehavior sut = new()
		{
			IsSensitive = true,
			Writer = writer
		};

		sut.Attach(input);

		RoutedEventArgs args = new(TextBox.CopyingToClipboardEvent);

		// Act
		sut.Detach();

		input.RaiseEvent(args);

		// Assert
		args.Handled
			.Should()
			.BeFalse();

		await writer
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}
	#endregion
}
