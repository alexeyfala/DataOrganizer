using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using System.Linq;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Helpers;

/// <summary>
/// Tests of <see cref="TextMatchFinder" /> type.
/// </summary>
[TestFixture]
internal sealed class TextMatchFinderTests
{
	#region Data
	/// <summary>
	/// Character of two UTF-16 units.
	/// </summary>
	private const string Emoji = "😀";

	/// <summary>
	/// White space longer than the part of a line shown before a match.
	/// </summary>
	private const string LongSpace = "                                        ";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: the piece of a match across a line break ends with the match.
	/// </summary>
	[Test]
	public void Find_Accepts_A_Query_With_A_Line_Break()
	{
		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find("first\nsecond", TextQueryFactory.CreateTextQuery("st\nse"))];

		// Assert
		matches.Select(static x => x.Piece)
			.Should()
			.Equal("first\nse");
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: the case and the whole word of the query count.
	/// </summary>
	[Test]
	public void Find_Compares_By_The_Rules_Of_The_Query()
	{
		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find("Needle needles needle", TextQueryFactory.CreateTextQuery(matchCase: true, wholeWord: true))];

		// Assert
		matches.Select(static x => x.MatchStart)
			.Should()
			.Equal(15);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: the piece of a long line begins 30 characters before the match and ends 200
	/// after it, an ellipsis marks each cut end, and it does not reach into the neighbouring lines.
	/// </summary>
	[Test]
	public void Find_Cuts_A_Piece_Out_Of_A_Long_Line()
	{
		// Arrange
		string lead = new('a', 100);

		string tail = new('b', 300);

		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find($"first\n{lead}needle{tail}\nneedle\nlast", TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.Select(static x => x.Piece)
			.Should()
			.Equal($"…{lead[..30]}needle{tail[..200]}…", "needle");

		matches.Select(static x => x.MatchStart)
			.Should()
			.Equal(31, 0);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: every match of a line is found regardless of case, each beginning after the end
	/// of the one before it.
	/// </summary>
	[Test]
	public void Find_Finds_Every_Match_Of_A_Line_Regardless_Of_Case()
	{
		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find("Aaa aA", TextQueryFactory.CreateTextQuery("AA"))];

		// Assert
		matches.Select(static x => x.MatchStart)
			.Should()
			.Equal(0, 4);

		matches.Select(static x => x.MatchLength)
			.Should()
			.Equal(2, 2);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: a character of two units stays whole at both ends of a piece.
	/// </summary>
	[Test]
	public void Find_Keeps_The_Characters_Of_Two_Units_Whole()
	{
		// Arrange
		string lead = string.Concat(Enumerable.Repeat(Emoji, 16));

		// The only such character after the match lies across the end of the piece: among others, a wrong place looks right.
		string tail = new('b', 199);

		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find($"{lead}a#{tail}{Emoji}{tail}", TextQueryFactory.CreateTextQuery("#"))];

		// Assert
		matches.Select(static x => x.Piece)
			.Should()
			.Equal($"…{string.Concat(Enumerable.Repeat(Emoji, 14))}a#{tail}…");

		matches.Select(static x => x.MatchStart)
			.Should()
			.Equal(30);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: the piece of a line begins with no white space but that of the match, and an
	/// ellipsis marks only text left out before it, not an indent.
	/// </summary>
	[TestCase("\t  needle", "needle", "needle", 0)]
	[TestCase(LongSpace + "needle", "needle", "needle", 0)]
	[TestCase("a" + LongSpace + "needle", "needle", "…needle", 1)]
	[TestCase("a    b", "   ", "a    b", 1)]
	[TestCase("    b", "   ", "    b", 0)]
	public void Find_Leaves_Leading_White_Space_Out(
		string text,
		string query,
		string expectedPiece,
		int expectedStart)
	{
		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find(text, TextQueryFactory.CreateTextQuery(query))];

		// Assert
		matches.Select(static x => x.Piece)
			.Should()
			.Equal(expectedPiece);

		matches.Select(static x => x.MatchStart)
			.Should()
			.Equal(expectedStart);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: white space alone left out after a piece takes no ellipsis.
	/// </summary>
	[Test]
	public void Find_Leaves_Trailing_White_Space_Unmarked()
	{
		// Arrange
		string space = new(' ', 300);

		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find($"needle{space}", TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.Select(static x => x.Piece)
			.Should()
			.Equal($"needle{space[..200]}");
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: CR LF, LF and CR each end one line, also when lines without a match lie between.
	/// </summary>
	[Test]
	public void Find_Numbers_The_Lines_By_Every_Kind_Of_Line_Break()
	{
		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find("x\r\nx\nx\r\r\nx\n\n\rx", TextQueryFactory.CreateTextQuery("x"))];

		// Assert
		matches.Select(static x => x.LineNumber)
			.Should()
			.Equal(1, 2, 3, 5, 8);
	}

	/// <summary>
	/// <see cref="TextMatchFinder.Find" />: the offset counts from the start of the text, whatever the line and its piece are.
	/// </summary>
	[Test]
	public void Find_Tells_The_Offset_In_The_Whole_Text()
	{
		// Arrange
		string lead = new('a', 100);

		// Act
		TextMatch[] matches = [.. TextMatchFinder.Find($"needle\r\n{lead}needle", TextQueryFactory.CreateTextQuery())];

		// Assert
		matches.Select(static x => x.Offset)
			.Should()
			.Equal(0, 108);
	}
	#endregion
}
