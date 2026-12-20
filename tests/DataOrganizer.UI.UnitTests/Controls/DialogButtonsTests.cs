using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Input;
using DataOrganizer.UI.Controls;
using Material.Icons.Avalonia;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls;

/// <summary>
/// Tests of <see cref="DialogButtons" /> type.
/// </summary>
[TestFixture]
internal sealed class DialogButtonsTests
{
	#region Methods
	/// <summary>
	/// <see cref="DialogButtons" />: once buttons whose main one has a list have left the window, as a dialog that closed,
	/// Enter in the window no longer runs <see cref="DialogButtons.Command" />.
	/// </summary>
	[AvaloniaTest]
	public void Enter_After_The_Buttons_Leave_The_Window_Runs_Nothing()
	{
		// Arrange
		int runs = 0;

		TextBox field = new();

		DialogButtons sut = new()
		{
			CancelCommand = new RelayCommand(static () => { }),
			Command = new RelayCommand(() => runs++),
			SecondaryCommand = new RelayCommand(static () => { }),
			SecondaryText = "Apply and show",
			Text = "Apply"
		};

		StackPanel panel = new()
		{
			Children =
			{
				field,
				sut
			}
		};

		Window window = new()
		{
			Content = panel
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = field.Focus();

		// Act
		_ = panel.Children.Remove(sut);

		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		// Assert
		runs
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="DialogButtons" />: Enter in a field of the dialog runs <see cref="DialogButtons.Command" /> once, whether
	/// the main button has a list or not.
	/// </summary>
	[AvaloniaTest]
	public void Enter_Runs_The_Main_Command_Once([Values] bool hasSecondaryText)
	{
		// Arrange
		int runs = 0;

		TextBox field = new();

		DialogButtons sut = new()
		{
			CancelCommand = new RelayCommand(static () => { }),
			Command = new RelayCommand(() => runs++),
			SecondaryCommand = new RelayCommand(static () => { }),
			SecondaryText = hasSecondaryText ? "Apply and show" : null,
			Text = "Apply"
		};

		Window window = new()
		{
			Content = new StackPanel
			{
				Children =
				{
					field,
					sut
				}
			}
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Enter is pressed in a field, as in a dialog.
		_ = field.Focus();

		// Act
		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		// Assert
		runs
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="DialogButtons" />: the bar itself is no element for UI Automation, so its buttons stand right in the
	/// dialog.
	/// </summary>
	[AvaloniaTest]
	public void OnCreateAutomationPeer_Keeps_The_Bar_Out_Of_UI_Automation()
	{
		// Arrange
		DialogButtons sut = new();

		// Act
		AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(sut);

		// Assert
		peer.IsControlElement()
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogButtons" />: the first button runs <see cref="DialogButtons.Command" />, shows
	/// <see cref="DialogButtons.Text" /> and takes Enter; the second runs <see cref="DialogButtons.CancelCommand" /> and takes
	/// Esc.
	/// </summary>
	[AvaloniaTest]
	public void Template_Gives_Each_Button_Its_Command_And_Key()
	{
		// Arrange
		RelayCommand command = new(static () => { });

		RelayCommand cancelCommand = new(static () => { });

		DialogButtons sut = new()
		{
			CancelCommand = cancelCommand,
			Command = command,
			Text = "Apply"
		};

		Window window = new()
		{
			Content = sut
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Button[] buttons = [.. sut.GetVisualDescendants().OfType<Button>()];

		buttons.Select(static x => x.Command)
			.Should()
			.Equal(command, cancelCommand);

		buttons.Select(static x => x.IsDefault)
			.Should()
			.Equal(true, false);

		buttons.Select(static x => x.IsCancel)
			.Should()
			.Equal(false, true);

		buttons[0].Content
			.Should()
			.Be("Apply");
	}

	/// <summary>
	/// <see cref="DialogButtons.SecondaryText" />: of the two parts of the main button, the one that runs
	/// <see cref="DialogButtons.Command" /> is named for UI Automation by <see cref="DialogButtons.Text" />, and the arrow that
	/// opens the list by another text, not left without a name.
	/// </summary>
	[AvaloniaTest]
	public void Template_With_SecondaryText_Names_Both_Parts_Of_The_Main_Button()
	{
		// Arrange
		DialogButtons sut = new()
		{
			CancelCommand = new RelayCommand(static () => { }),
			Command = new RelayCommand(static () => { }),
			SecondaryCommand = new RelayCommand(static () => { }),
			SecondaryText = "Apply and show",
			Text = "Apply"
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		SplitButton main = sut
			.GetVisualDescendants()
			.OfType<SplitButton>()
			.Single();

		// Act
		string[] result =
		[
			.. main
				.GetVisualDescendants()
				.OfType<Button>()
				.Select(static x => ControlAutomationPeer.CreatePeerForElement(x).GetName())
		];

		// Assert
		result
			.Should()
			.HaveCount(2)
			.And
			.StartWith("Apply")
			.And
			.NotContain(string.Empty)
			.And
			.OnlyHaveUniqueItems();
	}

	/// <summary>
	/// <see cref="DialogButtons.SecondaryText" />: the main button, the only one shown, runs
	/// <see cref="DialogButtons.Command" /> and shows <see cref="DialogButtons.Text" />, and its list, which opens below it,
	/// offers <see cref="DialogButtons.SecondaryText" /> without an icon, which runs
	/// <see cref="DialogButtons.SecondaryCommand" />.
	/// </summary>
	[AvaloniaTest]
	public void Template_With_SecondaryText_Offers_It_In_The_List_Of_The_Main_Button()
	{
		// Arrange
		RelayCommand command = new(static () => { });

		RelayCommand secondaryCommand = new(static () => { });

		DialogButtons sut = new()
		{
			CancelCommand = new RelayCommand(static () => { }),
			Command = command,
			SecondaryCommand = secondaryCommand,
			SecondaryText = "Apply and show",
			Text = "Apply"
		};

		Window window = new()
		{
			Content = sut
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		SplitButton main = sut
			.GetVisualDescendants()
			.OfType<SplitButton>()
			.Single();

		// Act
		main.Flyout!.ShowAt(main);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		FlyoutButton item = (FlyoutButton)((Flyout)main.Flyout).Content!;

		// The main button without a list.
		Button confirm = sut
			.GetVisualDescendants()
			.OfType<Button>()
			.Single(static x => x.Name == "Confirm");

		main.IsVisible
			.Should()
			.BeTrue();

		confirm.IsVisible
			.Should()
			.BeFalse();

		main.Command
			.Should()
			.Be(command);

		main.Content
			.Should()
			.Be("Apply");

		main.Classes
			.Should()
			.Contain("down");

		item.Command
			.Should()
			.Be(secondaryCommand);

		item.Header
			.Should()
			.Be("Apply and show");

		item.GetVisualDescendants().OfType<MaterialIcon>()
			.Should()
			.BeEmpty();
	}
	#endregion
}
