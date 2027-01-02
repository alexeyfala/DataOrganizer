using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="SearchHighlightBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SearchHighlightBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="SearchHighlightBehavior.Query" />: the matches keep the text color of the theme.
	/// </summary>
	[AvaloniaTest]
	public void Query_Leaves_The_Text_Color_To_The_Theme()
	{
		// Arrange
		TextBlock textBlock = new();

		SearchHighlightBehavior sut = new()
		{
			SourceText = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(sut);

		// Act
		sut.Query = "log";

		// Assert
		textBlock.Inlines
			.Should()
			.OnlyContain(static x => !x.IsSet(TextElement.ForegroundProperty));
	}

	/// <summary>
	/// <see cref="SearchHighlightBehavior.Query" />: each match is painted with the text highlight.
	/// </summary>
	[AvaloniaTest]
	public void Query_Paints_The_Matches_With_The_Text_Highlight()
	{
		// Arrange
		TextBlock textBlock = new();

		SearchHighlightBehavior sut = new()
		{
			SourceText = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(sut);

		// Act
		sut.Query = "log";

		// Assert
		textBlock.Inlines!
			.Select(static x => x.Background)
			.Should()
			.Equal(TextHighlight.Brush, null, TextHighlight.Brush);
	}

	/// <summary>
	/// <see cref="SearchHighlightBehavior.Query" />: the first match is scrolled into view, and a query without a match goes
	/// back to the start of the text.
	/// </summary>
	[AvaloniaTest]
	public void Query_Scrolls_To_The_First_Match()
	{
		// Arrange
		TextBlock textBlock = new();

		SearchHighlightBehavior sut = new()
		{
			SourceText = string.Concat(Enumerable.Repeat("line\n", 50)) + "needle" + string.Concat(Enumerable.Repeat("\nline", 50))
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(sut);

		ScrollViewer scroll = new()
		{
			Content = textBlock,
			Height = 40.0
		};

		_ = HeadlessWindow.Show(scroll);

		// Act
		sut.Query = "needle";

		Dispatcher
			.UIThread
			.RunJobs();

		double matchOffset = scroll.Offset.Y;

		sut.Query = "absent";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		matchOffset
			.Should()
			.BeGreaterThan(0.0);

		scroll.Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="SearchHighlightBehavior.Query" />: the first match of a query set after the block has left the tree and
	/// come back is scrolled into view.
	/// </summary>
	[AvaloniaTest]
	public void Query_Scrolls_To_The_First_Match_After_The_Block_Comes_Back()
	{
		// Arrange
		TextBlock textBlock = new();

		SearchHighlightBehavior sut = new()
		{
			SourceText = string.Concat(Enumerable.Repeat("line\n", 50)) + "needle" + string.Concat(Enumerable.Repeat("\nline", 50))
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(sut);

		ScrollViewer scroll = new()
		{
			Content = textBlock,
			Height = 40.0
		};

		Window window = HeadlessWindow.Show(scroll);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = scroll;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		sut.Query = "needle";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		scroll.Offset.Y
			.Should()
			.BeGreaterThan(0.0);
	}

	/// <summary>
	/// <see cref="SearchHighlightBehavior.Query" />: the first match of a query set before the block has come into its scroll
	/// viewer is scrolled into view once the block is there.
	/// </summary>
	[AvaloniaTest]
	public void Query_Scrolls_To_The_First_Match_As_The_Block_Comes_Into_The_Tree()
	{
		// Arrange
		TextBlock textBlock = new();

		Interaction
			.GetBehaviors(textBlock)
			.Add(new SearchHighlightBehavior
			{
				Query = "needle",
				SourceText = string.Concat(Enumerable.Repeat("line\n", 50)) + "needle" + string.Concat(Enumerable.Repeat("\nline", 50))
			});

		ScrollViewer scroll = new()
		{
			Content = textBlock,
			Height = 40.0
		};

		// Act
		HeadlessWindow.Show(scroll);

		// Assert
		scroll.Offset.Y
			.Should()
			.BeGreaterThan(0.0);
	}
	#endregion
}
