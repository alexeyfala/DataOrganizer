using Autofac.Extras.Moq;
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
/// Tests of <see cref="EntityCreationView" /> type.
/// </summary>
[TestFixture]
internal sealed class EntityCreationViewTests
{
	#region Methods
	/// <summary>
	/// <see cref="EntityCreationViewModel.Header" />: a header too long for the dialog is cut with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void Header_Is_Cut_With_An_Ellipsis()
	{
		// Arrange
		const string header = "Header";

		using AutoMock mock = AutoMock.GetLoose();

		EntityCreationViewModel viewModel = mock.Create<EntityCreationViewModel>();

		viewModel.Header = header;

		Window window = new()
		{
			Content = new EntityCreationView(viewModel)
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
	#endregion
}
