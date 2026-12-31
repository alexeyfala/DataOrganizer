using DataOrganizer.Documents.TextProcessing.Dto;
using System.Collections.Generic;

namespace DataOrganizer.Documents.TextProcessing.Helpers;

/// <summary>
/// Splits text into ordered plain / matched segments around a search query.
/// </summary>
public static class SearchHighlight
{
	#region Methods
	/// <summary>
	/// Splits <paramref name="text" /> into ordered segments, flagging each match of <paramref name="query" />. No query
	/// yields a single plain segment.
	/// </summary>
	public static IReadOnlyList<SearchHighlightSegment> SplitSegments(string? text, TextQuery? query)
	{
		if (string.IsNullOrEmpty(text))
		{
			return [];
		}

		if (query is null)
		{
			return [new SearchHighlightSegment(text, IsMatch: false)];
		}

		List<SearchHighlightSegment> segments = [];

		int length = query
			.Text
			.Length;

		int index = 0;

		foreach (int matchStart in TextQueryFinder.Find(text, query))
		{
			if (matchStart > index)
			{
				segments.Add(new SearchHighlightSegment(text[index..matchStart], IsMatch: false));
			}

			segments.Add(new SearchHighlightSegment(text.Substring(matchStart, length), IsMatch: true));

			index = matchStart + length;
		}

		if (index < text.Length)
		{
			segments.Add(new SearchHighlightSegment(text[index..], IsMatch: false));
		}

		return segments;
	}
	#endregion
}
