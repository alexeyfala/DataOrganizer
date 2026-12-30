using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.Shared.Constants;
using System;
using System.Collections.Generic;

namespace DataOrganizer.Documents.ContentSearch.Helpers;

/// <summary>
/// Finds the matches of a query in a text, line by line.
/// </summary>
internal static class TextMatchFinder
{
	#region Data
	/// <summary>
	/// Longest part of a line that a piece shows before the match: with more, a narrow window would cut the match off.
	/// </summary>
	private const int MaxLeadLength = 30;

	/// <summary>
	/// Longest part of a line that a piece shows after the match.
	/// </summary>
	private const int MaxTailLength = 200;
	#endregion

	#region Methods
	/// <summary>
	/// Finds the matches of <paramref name="query" /> one after another. The lines end as in the text editor: by CR LF, LF or
	/// CR.
	/// </summary>
	public static IEnumerable<TextMatch> Find(string text, TextQuery query)
	{
		int lineNumber = 1;

		int lineStart = 0;

		int lineEnd = FindLineEnd(text, lineStart);

		int length = query
			.Text
			.Length;

		foreach (int offset in TextQueryFinder.Find(text, query))
		{
			while (offset > lineEnd)
			{
				lineNumber++;

				lineStart = SkipLineBreak(text, lineEnd);

				lineEnd = FindLineEnd(text, lineStart);
			}

			int pieceStart = FindPieceStart(text, lineStart, offset);

			string startMark = GetCutMark(text, lineStart, pieceStart);

			int matchEnd = offset + length;

			int pieceEnd = FindPieceEnd(text, matchEnd, lineEnd);

			yield return new()
			{
				LineNumber = lineNumber,
				MatchLength = length,
				MatchStart = startMark.Length + offset - pieceStart,
				Offset = offset,
				Piece = startMark + text[pieceStart..pieceEnd] + GetCutMark(text, pieceEnd, lineEnd)
			};
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the end of the line that starts at <paramref name="lineStart" />, before its line break.
	/// </summary>
	private static int FindLineEnd(string text, int lineStart)
	{
		int length = text
			.AsSpan(lineStart)
			.IndexOfAny('\r', '\n');

		return length < 0 ? text.Length : lineStart + length;
	}

	/// <summary>
	/// Returns the end of the piece around a match; a surrogate pair stays whole.
	/// </summary>
	private static int FindPieceEnd(
		string text,
		int matchEnd,
		int lineEnd)
	{
		if (lineEnd - matchEnd <= MaxTailLength)
		{
			return Math.Max(lineEnd, matchEnd);
		}

		int end = matchEnd + MaxTailLength;

		return char.IsHighSurrogate(text[end - 1]) ? end - 1 : end;
	}

	/// <summary>
	/// Returns the start of the piece around a match, the white space before it left out; a surrogate pair stays whole.
	/// </summary>
	private static int FindPieceStart(
		string text,
		int lineStart,
		int matchStart)
	{
		int start = Math.Max(lineStart, matchStart - MaxLeadLength);

		if (start > lineStart && char.IsLowSurrogate(text[start]))
		{
			start++;
		}

		while (start < matchStart && char.IsWhiteSpace(text[start]))
		{
			start++;
		}

		return start;
	}

	/// <summary>
	/// Returns the mark of a part of a line left out of a piece; white space alone takes none.
	/// </summary>
	private static string GetCutMark(
		string text,
		int start,
		int end)
	{
		// A match across a line break ends after its line.
		return end < start || text.AsSpan(start, end - start).IsWhiteSpace()
			? string.Empty
			: Glyphs.HorizontalEllipsis;
	}

	/// <summary>
	/// Returns the start of the line after the line break at <paramref name="lineEnd" />.
	/// </summary>
	private static int SkipLineBreak(string text, int lineEnd)
	{
		return text.AsSpan(lineEnd).StartsWith("\r\n") ? lineEnd + 2 : lineEnd + 1;
	}
	#endregion
}
