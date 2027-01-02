using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using AwesomeAssertions;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Behaviors.Text;

/// <summary>
/// Tests of <see cref="MatchHighlightBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class MatchHighlightBehaviorTests
{
	#region Methods
	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: the matches of a query set after the block has left the tree and
	/// come back are highlighted.
	/// </summary>
	[AvaloniaTest]
	public void Query_Highlights_The_Matches_After_The_Block_Comes_Back()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		Window window = HeadlessWindow.Show(textBlock);

		MatchHighlightBehavior.SetQuery(window, TextQueryFactory.CreateTextQuery("log"));

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = textBlock;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		MatchHighlightBehavior.SetQuery(window, TextQueryFactory.CreateTextQuery("and"));

		// Assert
		textBlock.Inlines!.Select(static x => x.Background)
			.Should()
			.Equal(null, TextHighlight.Brush, null);
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: the matches of a new text are highlighted.
	/// </summary>
	[AvaloniaTest]
	public void Query_Highlights_The_Matches_Of_A_New_Text()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		MatchHighlightBehavior.SetQuery(textBlock, TextQueryFactory.CreateTextQuery("log"));

		// Act
		textBlock.Text = "Blog";

		// Assert
		textBlock.Inlines!.Cast<Run>().Select(static x => new { x.Text, x.Background })
			.Should()
			.Equal(
				new { Text = (string?)"B", Background = (IBrush?)null },
				new { Text = (string?)"log", Background = (IBrush?)TextHighlight.Brush });
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: the text stays whole, as the tip of a trimmed name reads it.
	/// </summary>
	[AvaloniaTest]
	public void Query_Keeps_The_Whole_Text()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		// Act
		MatchHighlightBehavior.SetQuery(textBlock, TextQueryFactory.CreateTextQuery("log"));

		// Assert
		textBlock.Text
			.Should()
			.Be("Log and log");
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: each match is painted with the text highlight.
	/// </summary>
	[AvaloniaTest]
	public void Query_Paints_The_Matches_With_The_Text_Highlight()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		// Act
		MatchHighlightBehavior.SetQuery(textBlock, TextQueryFactory.CreateTextQuery("log"));

		// Assert
		textBlock.Inlines!
			.Select(static x => x.Background)
			.Should()
			.Equal(TextHighlight.Brush, null, TextHighlight.Brush);
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: a query set on an ancestor reaches the text blocks inside it.
	/// </summary>
	[AvaloniaTest]
	public void Query_Reaches_The_Text_Blocks_Inside_The_Ancestor()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		Border ancestor = new()
		{
			Child = textBlock
		};

		// Act
		MatchHighlightBehavior.SetQuery(ancestor, TextQueryFactory.CreateTextQuery("log"));

		// Assert
		textBlock.Inlines!
			.Select(static x => x.Background)
			.Should()
			.Equal(TextHighlight.Brush, null, TextHighlight.Brush);
	}

	/// <summary>
	/// <see cref="MatchHighlightBehavior.QueryProperty" />: a removed query leaves the text without runs.
	/// </summary>
	[AvaloniaTest]
	public void Query_Removed_Leaves_The_Text_Without_Runs()
	{
		// Arrange
		TextBlock textBlock = new()
		{
			Text = "Log and log"
		};

		Interaction
			.GetBehaviors(textBlock)
			.Add(new MatchHighlightBehavior());

		MatchHighlightBehavior.SetQuery(textBlock, TextQueryFactory.CreateTextQuery("log"));

		// Act
		MatchHighlightBehavior.SetQuery(textBlock, null);

		// Assert
		textBlock.Inlines
			.Should()
			.BeNull();
	}
	#endregion
}
