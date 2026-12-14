using Autofac.Extras.Moq;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views.Dialogs;

/// <summary>
/// Tests of <see cref="KeyValueInputView" /> type.
/// </summary>
[TestFixture]
internal sealed class KeyValueInputViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="KeyValueInputViewModel.ConfirmSecondaryCommand" />: the command reaches the buttons of the dialog as the
	/// second way to confirm.
	/// </summary>
	[AvaloniaTest]
	public void ConfirmSecondaryCommand_Reaches_The_Dialog_Buttons()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		// Act
		KeyValueInputView view = new(viewModel);

		// Assert
		DialogButtons buttons = view
			.GetLogicalDescendants()
			.OfType<DialogButtons>()
			.Single();

		buttons.SecondaryCommand
			.Should()
			.BeSameAs(viewModel.ConfirmSecondaryCommand);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Header" />: a header too long for the dialog is cut with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void Header_Is_Cut_With_An_Ellipsis()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		viewModel.Header = "Header";

		KeyValueInputView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		// Act
		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextTrimming trimming = view.HeaderText.TextTrimming;

		window.Close();

		trimming
			.Should()
			.Be(TextTrimming.CharacterEllipsis);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Header" />: a header with the mask of a hidden value shows the mask and names it
	/// for UI Automation by words, keeping the rest of the header.
	/// </summary>
	[AvaloniaTest]
	public void Header_Names_The_Mask_Of_A_Hidden_Value_By_Words()
	{
		// Arrange
		const string prefix = "Edit «";

		const string suffix = "»";

		string mask = SecretMask.Apply(RandomString.Create(10), isHidden: true)!;

		string header = prefix + mask + suffix;

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		KeyValueInputView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		window.Show();

		// Act
		viewModel.Header = header;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		string? shown = view.HeaderText.Text;

		string name = ControlAutomationPeer
			.CreatePeerForElement(view.HeaderText)
			.GetName();

		window.Close();

		shown
			.Should()
			.Be(header);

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

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Header" />: the header shows above the inputs.
	/// </summary>
	[AvaloniaTest]
	public void Header_Reaches_The_Header_Text()
	{
		// Arrange
		const string header = "Header";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		KeyValueInputView view = new(viewModel);

		// Act
		viewModel.Header = header;

		// Assert
		view.HeaderText.Text
			.Should()
			.Be(header);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.IsKeyMasked" />, <see cref="KeyValueInputViewModel.IsValueMasked" />: a masked key
	/// or value is not given to UI Automation as a value, with the eye open or closed, and an open one is.
	/// </summary>
	[AvaloniaTest]
	public void IsKeyMasked_Hides_The_Masked_Inputs_From_UI_Automation(
		[Values] bool isMasked,
		[Values] bool isRevealed)
	{
		// Arrange
		const string key = "Key";

		const string value = "Value";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		viewModel.IsKeyMasked = isMasked;

		viewModel.IsValueInputVisible = true;

		viewModel.IsValueMasked = isMasked;

		viewModel.Key = key;

		viewModel.Value = value;

		KeyValueInputView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		window.Show();

		TextBox[] inputs =
		[
			.. view
				.GetLogicalDescendants()
				.OfType<TextBox>()
		];

		foreach (TextBox input in inputs)
		{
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
		string?[] expected = isMasked
			? [string.Empty, string.Empty]
			: [key, value];

		values
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.IsSensitive" />: the declaration reaches the behavior of both input fields.
	/// </summary>
	[AvaloniaTest]
	public void IsSensitive_Reaches_The_Copy_Behavior_Of_Both_Inputs([Values] bool isSensitive)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		viewModel.IsSensitive = isSensitive;

		KeyValueInputView view = new(viewModel);

		// Act
		SensitiveCopyBehavior[] behaviors =
		[
			.. view
				.GetLogicalDescendants()
				.OfType<TextBox>()
				.Select(x => Interaction
					.GetBehaviors(x)
					.OfType<SensitiveCopyBehavior>()
					.Single())
		];

		// Assert
		behaviors
			.Should()
			.HaveCount(2)
			.And
			.OnlyContain(x => x.IsSensitive == isSensitive);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Key" />: a key typed into the input that its check rejects shows its error under
	/// the input, though the input writes the key itself.
	/// </summary>
	[AvaloniaTest]
	public void Key_Shows_The_Error_Of_A_Typed_Key_Under_The_Input()
	{
		// Arrange
		const string error = "Taken";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		viewModel.Initialize(new()
		{
			DefaultButtonText = "Save",
			Header = "Rename",
			Key = "free",
			KeyValidator = static key => key == "taken" ? error : null
		});

		KeyValueInputView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TextBox input = view
			.GetLogicalDescendants()
			.OfType<TextBox>()
			.First();

		// Act
		input.Text = "taken";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		object[] shown = [.. DataValidationErrors.GetErrors(input) ?? []];

		window.Close();

		shown
			.Should()
			.Equal(error);
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.Key" />: the error of a given key that its check rejects shows under its input,
	/// and goes once the input holds an accepted key.
	/// </summary>
	[AvaloniaTest]
	public void Key_Takes_The_Error_Off_The_Input_Once_Accepted()
	{
		// Arrange
		const string error = "Taken";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		viewModel.Initialize(new()
		{
			DefaultButtonText = "Save",
			Header = "Rename",
			Key = "taken",
			KeyValidator = static key => key == "taken" ? error : null
		});

		KeyValueInputView view = new(viewModel);

		Window window = new()
		{
			Content = view
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		TextBox input = view
			.GetLogicalDescendants()
			.OfType<TextBox>()
			.First();

		object[] shown = [.. DataValidationErrors.GetErrors(input) ?? []];

		// Act
		input.Text = "free";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		bool hasErrors = DataValidationErrors.GetHasErrors(input);

		window.Close();

		shown
			.Should()
			.Equal(error);

		hasErrors
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="KeyValueInputViewModel.SecondaryConfirmText" />: the text reaches the buttons of the dialog as the second
	/// way to confirm.
	/// </summary>
	[AvaloniaTest]
	public void SecondaryConfirmText_Reaches_The_Dialog_Buttons()
	{
		// Arrange
		const string text = "Save and show";

		using AutoMock mock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = mock.Create<KeyValueInputViewModel>();

		KeyValueInputView view = new(viewModel);

		// Act
		viewModel.SecondaryConfirmText = text;

		// Assert
		DialogButtons buttons = view
			.GetLogicalDescendants()
			.OfType<DialogButtons>()
			.Single();

		buttons.SecondaryText
			.Should()
			.Be(text);
	}
	#endregion
}
