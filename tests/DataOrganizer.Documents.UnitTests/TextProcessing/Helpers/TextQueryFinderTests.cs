using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;

namespace DataOrganizer.Documents.UnitTests.TextProcessing.Helpers;

/// <summary>
/// Tests of <see cref="TextQueryFinder" /> type.
/// </summary>
[TestFixture]
internal sealed class TextQueryFinderTests
{
	#region Methods
	/// <summary>
	/// <see cref="TextQueryFinder.Find" />: a whole word has no letter, digit, underscore or combining mark next to it.
	/// </summary>
	[TestCase("foo foobar barfoo foo", "foo", new[] { 0, 18 })]
	[TestCase("foo_ _foo foo1 1foo foo", "foo", new[] { 20 })]
	[TestCase("и\u0306 и", "и", new[] { 3 })]
	[TestCase("мир Мир мирный замир МИР", "мир", new[] { 0, 4, 21 })]
	public void Find_Leaves_Out_The_Matches_Inside_Words(
		string text,
		string query,
		int[] expected)
	{
		// Act
		int[] starts = [.. TextQueryFinder.Find(text, TextQueryFactory.CreateTextQuery(query, wholeWord: true))];

		// Assert
		starts
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="TextQueryFinder.Find" />: an end of the query that is no part of a word may stand next to a word.
	/// </summary>
	[TestCase("Foo(x) MyFoo(x)", "Foo(", new[] { 0 })]
	[TestCase("bar(foo)baz", "(foo)", new[] { 3 })]
	public void Find_Lets_A_Bracket_Of_The_Query_Adjoin_A_Word(
		string text,
		string query,
		int[] expected)
	{
		// Act
		int[] starts = [.. TextQueryFinder.Find(text, TextQueryFactory.CreateTextQuery(query, wholeWord: true))];

		// Assert
		starts
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="TextQueryFinder.Find" />: a match that begins inside a place refused as part of a word is found.
	/// </summary>
	[Test]
	public void Find_Looks_Inside_A_Refused_Place()
	{
		// Act
		int[] starts = [.. TextQueryFinder.Find("ba a a", TextQueryFactory.CreateTextQuery("a a", wholeWord: true))];

		// Assert
		starts
			.Should()
			.Equal(3);
	}

	/// <summary>
	/// <see cref="TextQueryFinder.Find" />: upper and lower case are told apart only when the query asks for it.
	/// </summary>
	[TestCase(false, new[] { 0, 4, 8 })]
	[TestCase(true, new[] { 4 })]
	public void Find_Tells_Case_Apart_On_Request(bool matchCase, int[] expected)
	{
		// Act
		int[] starts = [.. TextQueryFinder.Find("foo Foo FOO", TextQueryFactory.CreateTextQuery("Foo", matchCase))];

		// Assert
		starts
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="TextQueryFinder.FindNearest" />: the match on either side of the offset is taken by its distance, by the rules
	/// of the query, and a text without a match gives none.
	/// </summary>
	[TestCase("needle needle", 2, 0)]
	[TestCase("needle needle", 5, 7)]
	[TestCase("needle needle", 100, 7)]
	[TestCase("needles needle", 0, 8)]
	[TestCase("needles", 0, null)]
	public void FindNearest_Takes_The_Match_By_Its_Distance(
		string text,
		int offset,
		int? expected)
	{
		// Act
		int? start = TextQueryFinder.FindNearest(
			text,
			TextQueryFactory.CreateTextQuery(wholeWord: true),
			offset);

		// Assert
		start
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="TextQueryFinder.IsWord" />: a piece is a word when it holds only characters of a word and none adjoins it.
	/// </summary>
	[TestCase("foo bar", 0, 3, true)]
	[TestCase("foobar", 0, 3, false)]
	[TestCase("foobar", 3, 3, false)]
	[TestCase("foo bar", 0, 7, false)]
	public void IsWord_Takes_Only_A_Whole_Word(
		string text,
		int start,
		int length,
		bool expected)
	{
		// Act
		bool isWord = TextQueryFinder.IsWord(text, start, length);

		// Assert
		isWord
			.Should()
			.Be(expected);
	}
	#endregion
}
