using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Serilog.Events;
using System;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Text;

/// <summary>
/// Tests of <see cref="ConsoleLogViewer" /> type.
/// </summary>
[TestFixture]
internal sealed class ConsoleLogViewerTests
{
	#region Data
	/// <summary>
	/// Name of the scroll viewer in the template of the text editor.
	/// </summary>
	private const string ScrollViewerName = "PART_ScrollViewer";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ConsoleLogViewer" />: a double click on spaces selects the whole run of them, as in the text editor.
	/// </summary>
	[AvaloniaTest]
	public void DoubleClick_On_Spaces_Selects_The_Whole_Run()
	{
		// Arrange
		ConsoleLogViewer sut = new()
		{
			Document = new("[INF]    Message")
		};

		Window window = HeadlessWindow.ShowInFluentTheme(sut);

		Point point = sut
			.TextArea
			.TextView
			.GetColumnCenter(7);

		// Act
		for (int i = 0; i < 2; i++)
		{
			window.Click(point);
		}

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.SelectedText
			.Should()
			.Be("    ");
	}

	/// <summary>
	/// <see cref="ConsoleLogViewer" />: a line appended while the view stands above the end brings the new line into
	/// view, though the height of the line is known only after the next layout pass.
	/// </summary>
	[AvaloniaTest]
	public void Follows_The_End_When_A_Line_Is_Appended_Out_Of_View()
	{
		// Arrange
		TextDocument document = new(string.Join('\n', Enumerable
			.Range(1, 100)
			.Select(static x => $"Line {x:D4}")));

		ConsoleLogViewer sut = new()
		{
			Document = document
		};

		HeadlessWindow.ShowInFluentTheme(sut);

		// Act
		document.Insert(document.TextLength, "\nLine 0101");

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		ScrollViewer scrollViewer = GetScrollViewer(sut);

		scrollViewer.Offset.Y
			.Should()
			.Be(scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="ConsoleLogViewer" />: text appended to the document brings the end of the text into view.
	/// </summary>
	[AvaloniaTest]
	public void Follows_The_End_When_Text_Is_Appended()
	{
		// Arrange
		TextDocument document = new();

		ConsoleLogViewer sut = new()
		{
			Document = document
		};

		HeadlessWindow.ShowInFluentTheme(sut);

		// Act
		document.Insert(
			document.TextLength,
			string.Join('\n', Enumerable
				.Range(1, 1000)
				.Select(static x => $"Line {x:D4}")));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		ScrollViewer scrollViewer = GetScrollViewer(sut);

		scrollViewer.Offset.Y
			.Should()
			.Be(scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
	}

	/// <summary>
	/// <see cref="ConsoleLogViewer" />: every log level has a colorizer of its own.
	/// </summary>
	[AvaloniaTest]
	public void Paints_Every_Log_Level()
	{
		// Act
		ConsoleLogViewer sut = new();

		// Assert
		sut.TextArea.TextView.LineTransformers
			.OfType<WordOccurrenceColorizer>()
			.Should()
			.HaveCount(Enum.GetValues<LogEventLevel>().Length);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the scroll viewer of the log viewer.
	/// </summary>
	private static ScrollViewer GetScrollViewer(ConsoleLogViewer viewer)
	{
		return viewer
			.GetVisualDescendants()
			.OfType<ScrollViewer>()
			.First(static x => x.Name == ScrollViewerName);
	}
	#endregion
}
