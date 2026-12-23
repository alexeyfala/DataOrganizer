using AvaloniaEdit.Document;
using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Enums;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Fakes;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.Documents.UnitTests.TextProcessing.Helpers;

/// <summary>
/// Tests of <see cref="CompositeFoldingStrategy" /> type.
/// </summary>
[TestFixture]
internal sealed partial class CompositeFoldingStrategyTests
{
	#region Data
	/// <summary>
	/// Columns from one tab stop to the next.
	/// </summary>
	private const int TabSize = 4;

	/// <summary>
	/// Five lines of one character each.
	/// </summary>
	private const string Text = "a\nb\nc\nd\ne";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="CompositeFoldingStrategy.Create" />: the rules of indentation fold the runs of imports and of comments
	/// and the indented blocks.
	/// </summary>
	[Test]
	public void Create_Folds_The_Imports_The_Comments_And_The_Blocks_By_Indentation()
	{
		// Arrange
		SyntaxFoldingRules rules = new()
		{
			ImportLine = ImportRegex(),
			Kind = SyntaxFoldingKind.Indentation,
			LineComment = LineCommentRegex()
		};

		TextDocument document = new("import a\nimport b\n// c\n// d\ne\n  f");

		// Act
		CompositeFoldingStrategy sut = CompositeFoldingStrategy.Create(rules, TabSize);

		// Assert
		FoldingLines.GetLines(document, sut.CreateNewFoldings(document.Text, []))
			.Should()
			.Equal(
				new LineRange(1, 2),
				new LineRange(3, 4),
				new LineRange(5, 6));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.Create" />: the rules of tags fold the regions alone, as the elements come from
	/// a parser.
	/// </summary>
	[Test]
	public void Create_Folds_The_Regions_Alone_By_Tags()
	{
		// Arrange
		SyntaxFoldingRules rules = new()
		{
			EndMarker = EndMarkerRegex(),
			Kind = SyntaxFoldingKind.Tags,
			StartMarker = StartMarkerRegex()
		};

		TextDocument document = new("<a>\n  <!-- #region B -->\n  <c />\n  <!-- #endregion -->\n</a>");

		// Act
		CompositeFoldingStrategy sut = CompositeFoldingStrategy.Create(rules, TabSize);

		// Assert
		FoldingLines.GetLines(document, sut.CreateNewFoldings(document.Text, []))
			.Should()
			.Equal(new LineRange(2, 4));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.Create" />: the rules of headings fold the sections and the comments.
	/// </summary>
	[Test]
	public void Create_Folds_The_Sections_And_The_Comments_By_Headings()
	{
		// Arrange
		SyntaxFoldingRules rules = new()
		{
			BlockCommentEnd = "-->",
			BlockCommentStart = "<!--",
			Kind = SyntaxFoldingKind.Headings
		};

		TextDocument document = new("# A\na\n<!-- b\nc -->\n# D\nd");

		// Act
		CompositeFoldingStrategy sut = CompositeFoldingStrategy.Create(rules, TabSize);

		// Assert
		FoldingLines.GetLines(document, sut.CreateNewFoldings(document.Text, []))
			.Should()
			.Equal(
				new LineRange(1, 4),
				new LineRange(3, 4),
				new LineRange(5, 6));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.Create" />: a tab indents a line by the given width, so it is deeper than four
	/// spaces only when it is wider.
	/// </summary>
	[Test]
	[TestCase(4, 0)]
	[TestCase(8, 1)]
	public void Create_Takes_The_Width_Of_A_Tab(int tabSize, int expectedCount)
	{
		// Act
		CompositeFoldingStrategy sut = CompositeFoldingStrategy.Create(new SyntaxFoldingRules(), tabSize);

		// Assert
		sut.CreateNewFoldings("    a\n\tb", [])
			.Should()
			.HaveCount(expectedCount);
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: a block that starts inside another and ends after it is
	/// left out, as blocks have to nest.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Drops_A_Block_That_Crosses_Another()
	{
		// Arrange
		TextDocument document = new(Text);

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(CreateBlock(document, 1, 3)),
			new FixedFoldingStrategy(CreateBlock(document, 2, 4)));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		FoldingLines.GetLines(document, foldings)
			.Should()
			.Equal(new LineRange(1, 3));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: the blocks found before join those of the ways, sorted by
	/// their start.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Joins_The_Found_Blocks_With_Those_Of_The_Ways()
	{
		// Arrange
		TextDocument document = new(Text);

		CompositeFoldingStrategy sut = new(new FixedFoldingStrategy(CreateBlock(document, 1, 2)));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, [CreateBlock(document, 3, 4)]);

		// Assert
		FoldingLines.GetLines(document, foldings)
			.Should()
			.Equal(new LineRange(1, 2), new LineRange(3, 4));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: a block that starts where another ends does not cross it,
	/// so both stay.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_A_Block_That_Starts_Where_Another_Ends()
	{
		// Arrange
		TextDocument document = new(Text);

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(CreateBlock(document, 1, 2)),
			new FixedFoldingStrategy(CreateBlock(document, 2, 3)));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		FoldingLines.GetLines(document, foldings)
			.Should()
			.Equal(new LineRange(1, 2), new LineRange(2, 3));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: of two blocks with the same bounds the block of the first
	/// way stays.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_Block_Of_The_First_Way_When_Two_Are_Alike()
	{
		// Arrange
		TextDocument document = new(Text);

		// The names tell the alike blocks apart.
		TextFolding first = CreateBlock(document, 1, 2) with
		{
			Name = "first"
		};

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(first),
			new FixedFoldingStrategy(CreateBlock(document, 1, 2) with
			{
				Name = "second"
			}));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		foldings
			.Should()
			.Equal(first);
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: blocks inside a block stay, one after the other.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_Blocks_That_Nest()
	{
		// Arrange
		TextDocument document = new(Text);

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(CreateBlock(document, 1, 5)),
			new FixedFoldingStrategy(CreateBlock(document, 2, 3), CreateBlock(document, 4, 5)));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		FoldingLines.GetLines(document, foldings)
			.Should()
			.Equal(
				new LineRange(1, 5),
				new LineRange(2, 3),
				new LineRange(4, 5));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: of the blocks of one line the block that starts first
	/// stays, whatever way found it.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_First_Block_Of_A_Line()
	{
		// Arrange
		TextDocument document = new(Text);

		// The first block holds the other one, so only their shared line tells them apart.
		TextFolding first = new()
		{
			EndOffset = document.GetLineByNumber(3).EndOffset,
			StartOffset = 0
		};

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(CreateBlock(document, 1, 2)),
			new FixedFoldingStrategy(first));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		foldings
			.Should()
			.Equal(first);
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: of two blocks with the same bounds the block found before
	/// stays.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_Found_Block_When_A_Way_Finds_One_Alike()
	{
		// Arrange
		TextDocument document = new(Text);

		// The names tell the alike blocks apart.
		TextFolding found = CreateBlock(document, 1, 2) with
		{
			Name = "found"
		};

		CompositeFoldingStrategy sut = new(new FixedFoldingStrategy(CreateBlock(document, 1, 2) with
		{
			Name = "way"
		}));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, [found]);

		// Assert
		foldings
			.Should()
			.Equal(found);
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: of the blocks that start together the outer one stays.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Keeps_The_Outer_Of_The_Blocks_That_Start_Together()
	{
		// Arrange
		TextDocument document = new(Text);

		CompositeFoldingStrategy sut = new(
			new FixedFoldingStrategy(CreateBlock(document, 1, 2)),
			new FixedFoldingStrategy(CreateBlock(document, 1, 3)));

		// Act
		IEnumerable<TextFolding> foldings = sut.CreateNewFoldings(document.Text, []);

		// Assert
		FoldingLines.GetLines(document, foldings)
			.Should()
			.Equal(new LineRange(1, 3));
	}

	/// <summary>
	/// <see cref="CompositeFoldingStrategy.CreateNewFoldings" />: the ways share one reading of the text.
	/// </summary>
	[Test]
	public void CreateNewFoldings_Reads_The_Text_Once_For_All_Ways()
	{
		// Arrange
		TextDocument document = new(Text);

		FixedFoldingStrategy first = new();

		FixedFoldingStrategy second = new();

		CompositeFoldingStrategy sut = new(first, second);

		// Act
		sut.CreateNewFoldings(document.Text, []);

		// Assert
		second.Texts
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeSameAs(first.Texts.Single());
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns a block from the end of a line to the end of another, as the blocks by indentation run.
	/// </summary>
	private static TextFolding CreateBlock(
		TextDocument document,
		int startLine,
		int endLine)
	{
		return new TextFolding
		{
			EndOffset = document.GetLineByNumber(endLine).EndOffset,
			StartOffset = document.GetLineByNumber(startLine).EndOffset
		};
	}

	/// <summary>
	/// Matches the line of an end marker.
	/// </summary>
	[GeneratedRegex(@"^\s*<!--\s*#endregion\b")]
	private static partial Regex EndMarkerRegex();

	/// <summary>
	/// Matches the line of an import.
	/// </summary>
	[GeneratedRegex("^import\\b")]
	private static partial Regex ImportRegex();

	/// <summary>
	/// Matches the token of a line comment.
	/// </summary>
	[GeneratedRegex("^//")]
	private static partial Regex LineCommentRegex();

	/// <summary>
	/// Matches the line of a start marker.
	/// </summary>
	[GeneratedRegex(@"^\s*<!--\s*#region\b")]
	private static partial Regex StartMarkerRegex();
	#endregion
}
