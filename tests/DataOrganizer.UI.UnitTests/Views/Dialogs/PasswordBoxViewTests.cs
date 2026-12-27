using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using DialogHostAvalonia;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views.Dialogs;

/// <summary>
/// Tests of <see cref="PasswordBoxView" /> type.
/// </summary>
[TestFixture]
internal sealed class PasswordBoxViewTests
{
	#region Data
	/// <summary>
	/// Name of the text block with the error of an input in the template of Material.
	/// </summary>
	private const string ErrorTextName = "PART_ErrorText";

	/// <summary>
	/// Height of a host the dialog of a new password does not fit in, as the popup of the favorites has by default.
	/// </summary>
	private const double LowHostHeight = 250.0;

	/// <summary>
	/// A password the policy accepts.
	/// </summary>
	private const string Password = "Password1!";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="PasswordBoxView" />: in a host lower than the dialog of a new password, the buttons stay in sight, out of
	/// the part that scrolls.
	/// </summary>
	[AvaloniaTest]
	public void Buttons_Stay_In_Sight_In_A_Low_Host()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = mock.Create<PasswordBoxViewModel>();

		viewModel.IsConfirmationVisible = true;

		PasswordBoxView view = new(viewModel);

		// The opening animation would scale the dialog while it is measured.
		DialogHost host = new()
		{
			DisableOpeningAnimation = true
		};

		Window window = new()
		{
			Content = host,
			Height = LowHostHeight
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = DialogHost.Show(view, host);

		Dispatcher
			.UIThread
			.RunJobs();

		DialogButtons buttons = view
			.GetVisualDescendants()
			.OfType<DialogButtons>()
			.Single();

		double bottom = GetRect(buttons, host).Bottom;

		ScrollViewer? scroller = buttons.FindAncestorOfType<ScrollViewer>();

		window.Close();

		// Assert
		bottom
			.Should()
			.BeLessThanOrEqualTo(LowHostHeight);

		scroller
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="PasswordBoxViewModel.Header" />: a header too long for the dialog is cut with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void Header_Is_Cut_With_An_Ellipsis()
	{
		// Arrange
		const string header = "Header";

		using AutoMock mock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = mock.Create<PasswordBoxViewModel>();

		viewModel.Header = header;

		Window window = new()
		{
			Content = new PasswordBoxView(viewModel)
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextTrimming trimming = window
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == header)
			.TextTrimming;

		window.Close();

		trimming
			.Should()
			.Be(TextTrimming.CharacterEllipsis);
	}

	/// <summary>
	/// <see cref="PasswordBoxView" />: neither the password nor its confirmation is given to UI Automation as a value, with
	/// the eye open or closed.
	/// </summary>
	[AvaloniaTest]
	public void Inputs_Give_No_Password_As_A_Value([Values] bool isRevealed)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = mock.Create<PasswordBoxViewModel>();

		viewModel.IsConfirmationVisible = true;

		PasswordBoxView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		window.Show();

		TextBox[] inputs = [view.PasswordInput, view.ConfirmationInput];

		foreach (TextBox input in inputs)
		{
			input.Text = Password;

			input.RevealPassword = isRevealed;
		}

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		string?[] values =
		[
			.. inputs.Select(x => ControlAutomationPeer
				.CreatePeerForElement(x)
				.GetProvider<IValueProvider>()!
				.Value)
		];

		// Assert
		values
			.Should()
			.HaveCount(2)
			.And
			.OnlyContain(x => string.IsNullOrEmpty(x));
	}

	/// <summary>
	/// <see cref="PasswordBoxView" />: in a host lower than the dialog of a new password, Enter in the first input scrolls to
	/// the confirmation, and the message of a mismatch shows in sight under it.
	/// </summary>
	[AvaloniaTest]
	public void Mismatch_Shows_Its_Message_In_A_Low_Host()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = mock.Create<PasswordBoxViewModel>();

		viewModel.IsConfirmationVisible = true;

		PasswordBoxView view = new(viewModel);

		// The opening animation would scale the dialog while it is measured.
		DialogHost host = new()
		{
			DisableOpeningAnimation = true
		};

		Window window = new()
		{
			Content = host,
			Height = LowHostHeight
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(view, host);

		Dispatcher
			.UIThread
			.RunJobs();

		view.PasswordInput.Text = Password;

		window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		view.ConfirmationInput.Text = "x";

		Dispatcher
			.UIThread
			.RunJobs();

		TextBlock message = view
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(static x => x.Name == ErrorTextName);

		DialogButtons buttons = view
			.GetVisualDescendants()
			.OfType<DialogButtons>()
			.Single();

		double messageBottom = GetRect(message, host).Bottom;

		double buttonsTop = GetRect(buttons, host).Top;

		window.Close();

		// Assert
		messageBottom
			.Should()
			.BeLessThanOrEqualTo(buttonsTop);
	}

	/// <summary>
	/// <see cref="PasswordBoxView" />: in a host lower than the dialog of a new password, the scroll bar keeps clear of the
	/// inputs, whose eyes are at their right edge.
	/// </summary>
	[AvaloniaTest]
	public void ScrollBar_Keeps_Clear_Of_The_Inputs_In_A_Low_Host()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = mock.Create<PasswordBoxViewModel>();

		viewModel.IsConfirmationVisible = true;

		PasswordBoxView view = new(viewModel);

		// The opening animation would scale the dialog while it is measured.
		DialogHost host = new()
		{
			DisableOpeningAnimation = true
		};

		Window window = new()
		{
			Content = host,
			Height = LowHostHeight
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = DialogHost.Show(view, host);

		Dispatcher
			.UIThread
			.RunJobs();

		ScrollViewer scroller = view
			.PasswordInput
			.FindAncestorOfType<ScrollViewer>()!;

		ScrollBar scrollBar = scroller
			.GetVisualDescendants()
			.OfType<ScrollBar>()
			.Single(x => x.TemplatedParent == scroller && x.Orientation == Orientation.Vertical);

		double barLeft = GetRect(scrollBar, host).Left;

		double inputRight = GetRect(view.PasswordInput, host).Right;

		window.Close();

		// Assert
		inputRight
			.Should()
			.BeLessThanOrEqualTo(barLeft);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the rectangle of a control in the coordinates of the root.
	/// </summary>
	private static Rect GetRect(Visual target, Visual root)
	{
		return new(target.TranslatePoint(default, root) ?? default, target.Bounds.Size);
	}
	#endregion
}
