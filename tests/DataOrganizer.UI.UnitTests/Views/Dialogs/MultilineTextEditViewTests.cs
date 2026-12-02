using Autofac.Extras.Moq;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Security.Helpers;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Behaviors.Security;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Views.Dialogs;

/// <summary>
/// Tests of <see cref="MultilineTextEditView" /> type.
/// </summary>
[TestFixture]
internal sealed class MultilineTextEditViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="MultilineTextEditViewModel.Header" />: a header too long for the dialog is cut with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void Header_Is_Cut_With_An_Ellipsis()
	{
		// Arrange
		const string header = "Header";

		using AutoMock mock = AutoMock.GetLoose();

		MultilineTextEditViewModel viewModel = mock.Create<MultilineTextEditViewModel>();

		viewModel.Header = header;

		Window window = new()
		{
			Content = new MultilineTextEditView(viewModel)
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
	/// <see cref="MultilineTextEditViewModel.Header" />: a header with the mask of a hidden value shows the mask and names it
	/// for UI Automation by words, keeping the rest of the header, in the header and in the field alike.
	/// </summary>
	[AvaloniaTest]
	public void Header_Names_The_Mask_Of_A_Hidden_Value_By_Words()
	{
		// Arrange
		const string prefix = "Note «";

		const string suffix = "»";

		string mask = SecretMask.Apply(RandomString.Create(10), isHidden: true)!;

		string header = prefix + mask + suffix;

		using AutoMock mock = AutoMock.GetLoose();

		MultilineTextEditViewModel viewModel = mock.Create<MultilineTextEditViewModel>();

		Window window = new()
		{
			Content = new MultilineTextEditView(viewModel)
		};

		window.Show();

		// Act
		viewModel.Header = header;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextBlock shown = window
			.GetVisualDescendants()
			.OfType<TextBlock>()
			.Single(x => x.Text == header);

		TextBox input = window
			.GetVisualDescendants()
			.OfType<TextBox>()
			.Single();

		string headerName = ControlAutomationPeer
			.CreatePeerForElement(shown)
			.GetName();

		string inputName = ControlAutomationPeer
			.CreatePeerForElement(input)
			.GetName();

		window.Close();

		headerName
			.Should()
			.StartWith(prefix)
			.And
			.EndWith(suffix)
			.And
			.NotContain(mask);

		headerName.Length
			.Should()
			.BeGreaterThan(prefix.Length + suffix.Length);

		inputName
			.Should()
			.Be(headerName);
	}

	/// <summary>
	/// <see cref="MultilineTextEditViewModel.IsSensitive" />: the declaration reaches the behavior that writes the copy.
	/// </summary>
	[AvaloniaTest]
	public void IsSensitive_Reaches_The_Copy_Behavior([Values] bool isSensitive)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		MultilineTextEditViewModel viewModel = mock.Create<MultilineTextEditViewModel>();

		viewModel.IsSensitive = isSensitive;

		MultilineTextEditView view = new(viewModel);

		// Act
		TextBox input = view
			.GetLogicalDescendants()
			.OfType<TextBox>()
			.Single();

		SensitiveCopyBehavior behavior = Interaction
			.GetBehaviors(input)
			.OfType<SensitiveCopyBehavior>()
			.Single();

		// Assert
		behavior.IsSensitive
			.Should()
			.Be(isSensitive);
	}
	#endregion
}
