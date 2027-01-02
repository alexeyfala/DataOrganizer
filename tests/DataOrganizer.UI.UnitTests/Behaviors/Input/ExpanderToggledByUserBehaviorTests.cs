using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;
using NSubstitute;
using System.Linq;
using System.Windows.Input;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ExpanderToggledByUserBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ExpanderToggledByUserBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="ExpanderToggledByUserBehavior" />: a click on the header of the expander runs the command once, whether it
	/// expands or collapses it.
	/// </summary>
	[AvaloniaTest]
	[TestCase(false)]
	[TestCase(true)]
	public void Click_On_The_Header_Runs_The_Command(bool isExpanded)
	{
		// Arrange
		ICommand command = Substitute.For<ICommand>();

		command
			.CanExecute(Arg.Any<object?>())
			.Returns(true);

		Expander expander = new()
		{
			Content = new TextBlock
			{
				Text = "Content"
			},
			Header = "Header",
			IsExpanded = isExpanded
		};

		Window window = HeadlessWindow.Show(expander);

		ExpanderToggledByUserBehavior sut = new()
		{
			Command = command
		};

		sut.Attach(expander);

		ToggleButton header = expander
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.First();

		Point point = window.CenterOf(header);

		window.MouseMove(point);

		// Act
		window.Click(point);

		// Assert
		command
			.Received(1)
			.Execute(null);
	}

	/// <summary>
	/// <see cref="ExpanderToggledByUserBehavior.Command" />: a command that cannot execute is not run when the user expands
	/// the expander.
	/// </summary>
	[AvaloniaTest]
	public void Command_Is_Skipped_When_It_Cannot_Execute()
	{
		// Arrange
		ICommand command = Substitute.For<ICommand>();

		command
			.CanExecute(Arg.Any<object?>())
			.Returns(false);

		Expander expander = new()
		{
			Content = new TextBlock
			{
				Text = "Content"
			},
			Header = "Header"
		};

		Window window = new()
		{
			Content = expander,
			Height = 200.0,
			Width = 300.0
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		ExpanderToggledByUserBehavior sut = new()
		{
			Command = command
		};

		sut.Attach(expander);

		ToggleButton header = expander
			.GetVisualDescendants()
			.OfType<ToggleButton>()
			.First();

		Point point = window.CenterOf(header);

		window.MouseMove(point);

		// Act
		window.Click(point);

		// Assert
		command
			.DidNotReceiveWithAnyArgs()
			.Execute(default);
	}
	#endregion
}
