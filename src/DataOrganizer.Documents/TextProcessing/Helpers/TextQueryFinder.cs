using DataOrganizer.Documents.TextProcessing.Dto;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DataOrganizer.Documents.TextProcessing.Helpers;

/// <summary>
/// Finds the matches of a query in a text by the rules common to the content search and the text editors.
/// </summary>
public static class TextQueryFinder
{
	#region Methods
	/// <summary>
	/// Returns the starts of the matches of <paramref name="query" />, each after the end of the one before it.
	/// </summary>
	public static IEnumerable<int> Find(string text, TextQuery query)
	{
		StringComparison comparison = query.MatchCase
			? StringComparison.Ordinal
			: StringComparison.OrdinalIgnoreCase;

		int length = query
			.Text
			.Length;

		int start = text.IndexOf(query.Text, comparison);

		while (start >= 0)
		{
			bool isMatch = !query.WholeWord || (IsWordBoundary(text, start) && IsWordBoundary(text, start + length));

			if (isMatch)
			{
				yield return start;
			}

			// A match may begin inside a place that was refused.
			start = text.IndexOf(
				query.Text,
				start + (isMatch ? length : 1),
				comparison);
		}
	}

	/// <summary>
	/// Returns the start of the match of <paramref name="query" /> nearest to <paramref name="offset" />; <c>null</c> when the
	/// text has none.
	/// </summary>
	public static int? FindNearest(
		string text,
		TextQuery query,
		int offset)
	{
		return Find(text, query)
			.Select(static x => (int?)x)
			.MinBy(x => Math.Abs(x.GetValueOrDefault() - offset));
	}

	/// <summary>
	/// Whether a piece of <paramref name="text" /> is a whole word: the characters of a word, with none next to them.
	/// </summary>
	public static bool IsWord(
		string text,
		int start,
		int length)
	{
		int end = start + length;

		return text[start..end].All(IsWordPart) && IsWordBoundary(text, start) && IsWordBoundary(text, end);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Whether <paramref name="offset" /> lies at an end of the text or beside a character that is no part of a word.
	/// </summary>
	private static bool IsWordBoundary(string text, int offset)
	{
		return offset == 0
			|| offset == text.Length
			|| !IsWordPart(text[offset - 1])
			|| !IsWordPart(text[offset]);
	}

	/// <summary>
	/// Whether the character belongs to a word, as the text editors take it: a letter, a digit, an underscore or a
	/// combining mark.
	/// </summary>
	private static bool IsWordPart(char c)
	{
		return c == '_'
			|| char.IsLetterOrDigit(c)
			|| char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark
				or UnicodeCategory.SpacingCombiningMark
				or UnicodeCategory.EnclosingMark;
	}
	#endregion
}
