using Autofac.Extras.Moq;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.DialogContracts.Enums;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Views.Dialogs;

/// <summary>
/// Tests of <see cref="YesNoCancelBoxView" /> type.
/// </summary>
[TestFixture]
internal sealed class YesNoCancelBoxViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="YesNoCancelBoxViewModel.GetResultAsync" />: the Escape key answers with the button
	/// that handles it in the shown variant.
	/// </summary>
	/// <remarks>
	/// The answer rests on Avalonia wiring <see cref="Button.IsCancel" /> to the key, so nothing but
	/// a test through the real input pipeline covers it.
	/// </remarks>
	[AvaloniaTest]
	public async Task Escape_Answers_With_The_Button_That_Handles_It([Values] YesNoCancelButtons variant)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = mock.Create<YesNoCancelBoxViewModel>();

		// The view carries the buttons on its own; a dialog host would only add a registry shared
		// with every other test.
		Window window = new()
		{
			Content = new YesNoCancelBoxView(viewModel)
		};

		window.Show();

		Task<YesNoCancelAnswer> answer = viewModel.GetResultAsync(new TaskCompletionSource().Task, variant);

		Dispatcher
			.UIThread
			.RunJobs();

		window.UpdateLayout();

		// Act
		window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		window.KeyReleaseQwerty(PhysicalKey.Escape, RawInputModifiers.None);

		Dispatcher
			.UIThread
			.RunJobs();

		YesNoCancelAnswer actual = await answer;

		// Closed before the assertion, otherwise a failure leaves the window to the following tests.
		window.Close();

		// Assert
		YesNoCancelAnswer expected = variant == YesNoCancelButtons.YesNo
			? YesNoCancelAnswer.No
			: YesNoCancelAnswer.Cancel;

		actual
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="YesNoCancelBoxViewModel.Text" />: a question with the mask of a hidden value shows the mask and names
	/// it for UI Automation by words, keeping the rest of the question.
	/// </summary>
	[AvaloniaTest]
	public void Text_Names_The_Mask_Of_A_Hidden_Value_By_Words()
	{
		// Arrange
		const string prefix = "Delete «";

		const string suffix = "»?";

		string mask = SecretMask.Apply(RandomString.Create(10), isHidden: true)!;

		string text = prefix + mask + suffix;

		using AutoMock mock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = mock.Create<YesNoCancelBoxViewModel>();

		Window window = new()
		{
			Content = new YesNoCancelBoxView(viewModel)
		};

		window.Show();

		// Act
		viewModel.Text = text;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextBlock question = window
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == text);

		string name = ControlAutomationPeer
			.CreatePeerForElement(question)
			.GetName();

		window.Close();

		name
			.Should()
			.StartWith(prefix)
			.And
			.EndWith(suffix)
			.And
			.NotContain(mask);

		name.Length
			.Should()
			.BeGreaterThan(prefix.Length + suffix.Length);
	}
	#endregion
}
