using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="TextBlockAutoToolTipBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class TextBlockAutoToolTipBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="TextBlockAutoToolTipBehavior" />: a text trimmed by a narrow window gets its tooltip after the block has
	/// left the tree and come back.
	/// </summary>
	[AvaloniaTest]
	public void SizeChanged_Shows_The_Trimmed_Text_After_The_Block_Comes_Back()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Value of a record"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new TextBlockAutoToolTipBehavior());

		Window window = HeadlessWindow.Show(textBlock);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = textBlock;

		Dispatcher
			.UIThread
			.RunJobs();

		object? tipOfWholeText = ToolTip.GetTip(textBlock);

		// Act
		window.Width = 50.0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		tipOfWholeText
			.Should()
			.BeNull();

		ToolTip.GetTip(textBlock)
			.Should()
			.Be("Value of a record");
	}
	#endregion
}
