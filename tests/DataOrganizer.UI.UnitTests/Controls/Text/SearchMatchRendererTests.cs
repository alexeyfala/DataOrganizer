using Avalonia;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.Utils;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Text;

/// <summary>
/// Tests of <see cref="SearchMatchRenderer" /> type.
/// </summary>
[TestFixture]
internal sealed class SearchMatchRendererTests
{
	#region Methods
	/// <summary>
	/// <see cref="SearchMatchRenderer.Draw" />: a match over several lines and a match of no length are painted where the
	/// engine places them.
	/// </summary>
	[AvaloniaTest]
	[TestCase("one\ntwo\nthree", "e\\ntwo\\nth")]
	[TestCase("one\n\ntwo", "^$")]
	[TestCase("one two", "\\b")]
	[TestCase("one two", "$")]
	public void Draw_Paints_The_Matches_Of_A_Regular_Expression(string text, string pattern)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(text)
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.UseRegex = true;

		editor.SearchPanel.SearchPattern = pattern;

		editor
			.SearchPanel
			.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SearchMatchRenderer sut = new(editor);

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(textView, context);
		}

		// Assert
		Size pixel = PixelSnapHelpers.GetPixelSize(textView);

		Rect[] expected = [.. sut
			.FindMatches(textView)
			.SelectMany(x => BackgroundGeometryBuilder.GetRectsForSegment(textView, x))
			.Select(x => new Rect(PixelSnapHelpers.Round(x.TopLeft, pixel), PixelSnapHelpers.Round(x.BottomRight, pixel)))];

		expected
			.Should()
			.NotBeEmpty();

		drawing.Children.Select(static x => x.GetBounds())
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="SearchMatchRenderer.FindMatches" />: a regular expression still being typed matches nothing.
	/// </summary>
	[AvaloniaTest]
	public void FindMatches_Finds_Nothing_For_A_Broken_Regular_Expression()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log (log")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.UseRegex = true;

		editor.SearchPanel.SearchPattern = "(log";

		editor
			.SearchPanel
			.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		SearchMatchRenderer sut = new(editor);

		// Act
		SimpleSegment[] matches = [.. sut.FindMatches(editor.TextArea.TextView)];

		// Assert
		matches
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SearchMatchRenderer.FindMatches" />: a closed panel shows no matches, though it keeps its text.
	/// </summary>
	[AvaloniaTest]
	public void FindMatches_Finds_Nothing_Once_The_Panel_Is_Closed()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log log")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.SearchPattern = "log";

		editor
			.SearchPanel
			.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SearchMatchRenderer sut = new(editor);

		int openCount = sut
			.FindMatches(textView)
			.Count();

		// Act
		editor
			.SearchPanel
			.Close();

		Dispatcher
			.UIThread
			.RunJobs();

		SimpleSegment[] matches = [.. sut.FindMatches(textView)];

		// Assert
		openCount
			.Should()
			.Be(2);

		matches
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SearchMatchRenderer.FindMatches" />: the options of the panel count.
	/// </summary>
	[AvaloniaTest]
	[TestCase("log", false, false, false, new[] { 0, 4, 8 })]
	[TestCase("log", true, false, false, new[] { 0, 8 })]
	[TestCase("log", false, true, false, new[] { 0, 4 })]
	[TestCase("l.g", false, false, false, new[] { 15 })]
	[TestCase("l.g", false, false, true, new[] { 0, 4, 8, 15 })]
	public void FindMatches_Follows_The_Options_Of_The_Panel(
		string pattern,
		bool matchCase,
		bool wholeWords,
		bool useRegex,
		int[] expected)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log Log logger l.g")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.SearchPattern = pattern;

		editor
			.SearchPanel
			.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SearchMatchRenderer sut = new(editor);

		// The options change after a search with the former ones.
		_ = sut.FindMatches(textView);

		// Act
		editor.SearchPanel.MatchCase = matchCase;

		editor.SearchPanel.WholeWords = wholeWords;

		editor.SearchPanel.UseRegex = useRegex;

		Dispatcher
			.UIThread
			.RunJobs();

		int[] offsets = [.. sut
			.FindMatches(textView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="SearchMatchRenderer.FindMatches" />: an edit of the text moves the matches.
	/// </summary>
	[AvaloniaTest]
	public void FindMatches_Follows_The_Text()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log log")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.SearchPattern = "log";

		editor
			.SearchPanel
			.Open();

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SearchMatchRenderer sut = new(editor);

		_ = sut.FindMatches(textView);

		// Act
		editor
			.Document
			.Insert(0, "a ");

		Dispatcher
			.UIThread
			.RunJobs();

		int[] offsets = [.. sut
			.FindMatches(textView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(2, 6);
	}

	/// <summary>
	/// <see cref="SearchMatchRenderer.FindMatches" />: only the matches in the visible lines are given.
	/// </summary>
	[AvaloniaTest]
	public void FindMatches_Gives_The_Visible_Lines_Only()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(string.Join('\n', Enumerable.Repeat("log", 1000)))
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.SearchPanel.SearchPattern = "log";

		editor
			.SearchPanel
			.Open();

		editor.ScrollToLine(500);

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SearchMatchRenderer sut = new(editor);

		// Act
		int[] offsets = [.. sut
			.FindMatches(textView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(textView.VisualLines.Select(static x => x.FirstDocumentLine.Offset));
	}
	#endregion
}
