using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using System.Collections.Generic;

namespace DataOrganizer.Documents.UnitTests.TextProcessing.Helpers;

/// <summary>
/// Tests of <see cref="SearchHighlight" /> type.
/// </summary>
[TestFixture]
internal sealed class SearchHighlightTests
{
	#region Methods
	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: empty text yields no segments, with or without a query.
	/// </summary>
	[Test]
	public void SplitSegments_Empty_Text_Yields_Nothing([Values] bool hasQuery)
	{
		// Arrange
		TextQuery? query = hasQuery ? TextQueryFactory.CreateTextQuery() : null;

		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments(string.Empty, query);

		// Assert
		result
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: every occurrence is flagged, with plain text between.
	/// </summary>
	[Test]
	public void SplitSegments_Flags_Every_Occurrence()
	{
		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments("a b a b a", TextQueryFactory.CreateTextQuery("a"));

		// Assert
		result
			.Should()
			.Equal(
				new SearchHighlightSegment("a", IsMatch: true),
				new SearchHighlightSegment(" b ", IsMatch: false),
				new SearchHighlightSegment("a", IsMatch: true),
				new SearchHighlightSegment(" b ", IsMatch: false),
				new SearchHighlightSegment("a", IsMatch: true));
	}

	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: a place that breaks the case or the whole word of the query is not
	/// flagged.
	/// </summary>
	[Test]
	public void SplitSegments_Follows_The_Rules_Of_The_Query()
	{
		// Arrange
		TextQuery query = TextQueryFactory.CreateTextQuery(
			"log",
			matchCase: true,
			wholeWord: true);

		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments("Log blog log", query);

		// Assert
		result
			.Should()
			.Equal(
				new SearchHighlightSegment("Log blog ", IsMatch: false),
				new SearchHighlightSegment("log", IsMatch: true));
	}

	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: matching is case-insensitive.
	/// </summary>
	[Test]
	public void SplitSegments_Matches_Case_Insensitively()
	{
		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments("The Apple", TextQueryFactory.CreateTextQuery("apple"));

		// Assert
		result
			.Should()
			.Equal(
				new SearchHighlightSegment("The ", IsMatch: false),
				new SearchHighlightSegment("Apple", IsMatch: true));
	}

	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: an unmatched query yields a single plain segment.
	/// </summary>
	[Test]
	public void SplitSegments_No_Match_Yields_Single_Plain_Segment()
	{
		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments("hello world", TextQueryFactory.CreateTextQuery("zzz"));

		// Assert
		result
			.Should()
			.Equal(new SearchHighlightSegment("hello world", IsMatch: false));
	}

	/// <summary>
	/// <see cref="SearchHighlight.SplitSegments" />: without a query the text is a single plain segment.
	/// </summary>
	[Test]
	public void SplitSegments_Without_A_Query_Yields_Single_Plain_Segment()
	{
		// Act
		IReadOnlyList<SearchHighlightSegment> result = SearchHighlight.SplitSegments("hello world", query: null);

		// Assert
		result
			.Should()
			.Equal(new SearchHighlightSegment("hello world", IsMatch: false));
	}
	#endregion
}
