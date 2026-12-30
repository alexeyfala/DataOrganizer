using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.NUnit;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;
using AvaloniaEdit.Utils;
using AwesomeAssertions;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.UnitTests.TestHelpers;
using System;
using System.Linq;
using System.Reactive.Linq;

namespace DataOrganizer.UI.UnitTests.Controls.Text;

/// <summary>
/// Tests of <see cref="SelectionOccurrenceRenderer" /> type.
/// </summary>
[TestFixture]
internal sealed class SelectionOccurrenceRendererTests
{
	#region Methods
	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.Draw" />: an occurrence hidden in a folded block is not painted.
	/// </summary>
	[AvaloniaTest]
	public void Draw_Leaves_Out_An_Occurrence_In_A_Folded_Block()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log {log} log")
		};

		FoldingManager
			.Install(editor.TextArea)
			.CreateFolding(4, 9)
			.IsFolded = true;

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(0, 3);

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(textView, context);
		}

		// Assert
		Point center = BackgroundGeometryBuilder
			.GetRectsForSegment(textView, new SimpleSegment(10, 3))
			.Single()
			.Center;

		drawing.Children
			.Should()
			.ContainSingle()
			.Which
			.GetBounds()
			.Contains(center)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.Draw" />: a view that has not laid out its lines yet is left alone.
	/// </summary>
	[AvaloniaTest]
	public void Draw_Needs_Laid_Out_Lines()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log log")
		};

		editor.Select(0, 3);

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(editor.TextArea.TextView, context);
		}

		// Assert
		drawing.Children
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.Draw" />: paints each occurrence with the text highlight.
	/// </summary>
	[AvaloniaTest]
	public void Draw_Paints_Each_Occurrence_With_The_Text_Highlight()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log Log logger LOG")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(0, 3);

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(textView, context);
		}

		// Assert
		// "Log" and "LOG", but not "logger".
		int[] offsets = [4, 15];

		Point[] centers = [.. offsets.Select(x => BackgroundGeometryBuilder
			.GetRectsForSegment(textView, new SimpleSegment(x, 3))
			.Single()
			.Center)];

		drawing.Children
			.Select(static x => x.GetBounds())
			.Should()
			.SatisfyRespectively(
				x => x.Contains(centers[0]).Should().BeTrue(),
				x => x.Contains(centers[1]).Should().BeTrue());

		drawing.Children
			.Should()
			.AllSatisfy(static x => x
				.Should()
				.BeOfType<GeometryDrawing>()
				.Which
				.Brush
				.Should()
				.BeSameAs(TextHighlight.Brush));
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.Draw" />: where text of one direction meets text of the other, every occurrence
	/// in view is painted.
	/// </summary>
	[AvaloniaTest]
	public void Draw_Paints_Every_Occurrence_In_View_Of_A_Line_Of_Two_Directions()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(string.Concat(Enumerable.Repeat("לוג ", 300).Concat(Enumerable.Repeat("log ", 300))))
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(0, 3);

		TextView textView = editor
			.TextArea
			.TextView;

		textView.EnsureVisualLines();

		double meeting = BackgroundGeometryBuilder
			.GetRectsForSegment(textView, new SimpleSegment(1200, 3))
			.Single()
			.X;

		// The text of the first direction starts at the meeting and runs to the left, out of view.
		((IScrollable)textView).Offset = new Vector(meeting - (textView.Bounds.Width / 2.0), 0.0);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(textView, context);
		}

		// Assert
		Rect view = new(textView.Bounds.Size);

		Point[] centers = [.. sut
			.FindOccurrences(textView)
			.SelectMany(x => BackgroundGeometryBuilder.GetRectsForSegment(textView, x))
			.Where(view.Contains)
			.Select(static x => x.Center)];

		centers
			.Should()
			.NotBeEmpty();

		centers.Where(x => !drawing.Children.Any(y => y.GetBounds().Contains(x)))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.Draw" />: of a line longer than the view only the part in view is painted,
	/// each occurrence where the engine places a piece of text.
	/// </summary>
	[AvaloniaTest]
	[TestCase("a log of the day, ", "log", false)]
	[TestCase("a log of the day, ", "log", true)]
	[TestCase("a log of the day, ", "log of the", true)]
	[TestCase("a log  of the day, ", " of", true)]
	[TestCase("oo", "o", false)]
	[TestCase("abc לוג abc, ", "לוג", false)]
	[TestCase("abc לוג abc, ", "לוג", true)]
	[TestCase("מידע לוג ", "לוג", false)]
	[TestCase("מידע לוג ", "לוג", true)]
	public void Draw_Paints_Of_A_Long_Line_The_Part_In_View_Only(
		string piece,
		string selected,
		bool wordWrap)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(string.Concat(Enumerable.Repeat(piece, 1000))),
			WordWrap = wordWrap
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(piece.IndexOf(selected, StringComparison.Ordinal), selected.Length);

		TextView textView = editor
			.TextArea
			.TextView;

		// A wrapped line moves only down, its first row in view cut in half by the edge, any other line only sideways.
		((IScrollable)textView).Offset = new Vector(10000.0, 10.5 * textView.DefaultLineHeight);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		DrawingGroup drawing = new();

		// Act
		using (DrawingContext context = drawing.Open())
		{
			sut.Draw(textView, context);
		}

		// Assert
		Rect view = new(textView.Bounds.Size);

		Size pixel = PixelSnapHelpers.GetPixelSize(textView);

		Rect[] expected = [.. sut
			.FindOccurrences(textView)
			.SelectMany(x => BackgroundGeometryBuilder.GetRectsForSegment(textView, x))
			.Where(view.Intersects)
			.Select(x => new Rect(PixelSnapHelpers.Round(x.TopLeft, pixel), PixelSnapHelpers.Round(x.BottomRight, pixel)))];

		expected
			.Should()
			.NotBeEmpty();

		drawing.Children.Select(static x => x.GetBounds())
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: only the piece selected in the own view is left out,
	/// though the text selected in the source is looked for.
	/// </summary>
	[AvaloniaTest]
	public void FindOccurrences_Leaves_Out_The_Piece_Selected_In_The_Own_View()
	{
		// Arrange
		TextDocument document = new("log Log logger LOG");

		TextEditor source = new()
		{
			Document = document
		};

		TextEditor editor = new()
		{
			Document = document
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		source.Select(0, 3);

		editor.Select(4, 3);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(source.TextArea));

		// Act
		int[] offsets = [.. sut
			.FindOccurrences(editor.TextArea.TextView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(0, 15);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: only the visible lines are looked through.
	/// </summary>
	[AvaloniaTest]
	public void FindOccurrences_Looks_At_The_Visible_Lines_Only()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(string.Join('\n', Enumerable.Repeat("log", 1000)))
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(0, 3);

		Dispatcher
			.UIThread
			.RunJobs();

		TextView textView = editor
			.TextArea
			.TextView;

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		// Act
		int[] offsets = [.. sut
			.FindOccurrences(textView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(textView.VisualLines
				.Skip(1)
				.Select(static x => x.FirstDocumentLine.Offset));
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: the text selected in the source is looked for,
	/// and the view without a selection of its own shows every occurrence.
	/// </summary>
	[AvaloniaTest]
	public void FindOccurrences_Looks_For_The_Text_Selected_In_The_Source()
	{
		// Arrange
		TextDocument document = new("log Log logger LOG");

		TextEditor source = new()
		{
			Document = document
		};

		TextEditor editor = new()
		{
			Document = document
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		source.Select(0, 3);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(source.TextArea));

		// Act
		int[] offsets = [.. sut
			.FindOccurrences(editor.TextArea.TextView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(0, 4, 15);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: a piece other than a word matches inside words too,
	/// in any case.
	/// </summary>
	[AvaloniaTest]
	[TestCase("log Log logger dialog LOG", 1, 2, new[] { 5, 9, 19, 23 })]
	[TestCase("a b A B ab", 0, 3, new[] { 4 })]
	public void FindOccurrences_Matches_Inside_Words_For_Another_Piece(
		string text,
		int start,
		int length,
		int[] expected)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(text)
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(start, length);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		// Act
		int[] offsets = [.. sut
			.FindOccurrences(editor.TextArea.TextView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: a selected word matches whole words only, in any case.
	/// </summary>
	[AvaloniaTest]
	[TestCase("log Log logger dialog LOG", 0, 3, new[] { 4, 22 })]
	[TestCase("file_name file_name2 file_name", 0, 9, new[] { 21 })]
	[TestCase("мир Мир мирный МИР", 0, 3, new[] { 4, 15 })]
	public void FindOccurrences_Matches_Whole_Words_For_A_Selected_Word(
		string text,
		int start,
		int length,
		int[] expected)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new(text)
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(start, length);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		// Act
		int[] offsets = [.. sut
			.FindOccurrences(editor.TextArea.TextView)
			.Select(static x => x.Offset)];

		// Assert
		offsets
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: only a selected piece of one line that is not
	/// whitespace is looked for.
	/// </summary>
	[AvaloniaTest]
	[TestCase(0, 0)]
	[TestCase(3, 2)]
	[TestCase(5, 7)]
	public void FindOccurrences_Needs_A_Piece_Of_One_Line(int start, int length)
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log  log\nlog  log\nlog  log")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.Select(start, length);

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		// Act
		SimpleSegment[] occurrences = [.. sut.FindOccurrences(editor.TextArea.TextView)];

		// Assert
		occurrences
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SelectionOccurrenceRenderer.FindOccurrences" />: a rectangular selection is not looked for.
	/// </summary>
	[AvaloniaTest]
	public void FindOccurrences_Skips_A_Rectangular_Selection()
	{
		// Arrange
		TextEditor editor = new()
		{
			Document = new("log log")
		};

		HeadlessWindow.ShowInFluentTheme(editor);

		editor.TextArea.Selection = new RectangleSelection(
			editor.TextArea,
			new TextViewPosition(1, 1),
			new TextViewPosition(1, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		SelectionOccurrenceRenderer sut = new(editor.TextArea, Observable.Return(editor.TextArea));

		// Act
		SimpleSegment[] occurrences = [.. sut.FindOccurrences(editor.TextArea.TextView)];

		// Assert
		occurrences
			.Should()
			.BeEmpty();
	}
	#endregion
}
