using Autofac.Extras.Moq;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views.Dialogs;

/// <summary>
/// Tests of <see cref="PasswordBoxView" /> type.
/// </summary>
[TestFixture]
internal sealed class PasswordBoxViewTests
{
	#region Methods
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
			input.Text = "Password1!";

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
	#endregion
}
