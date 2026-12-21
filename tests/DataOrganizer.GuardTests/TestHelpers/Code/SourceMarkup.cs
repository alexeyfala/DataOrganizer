using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads a sample of code written with the marks of Microsoft.CodeAnalysis.Testing: <c>[|…|]</c> marks a place,
/// <c>{|CS0103:…|}</c> an error the sample holds on purpose; marks may nest.
/// </summary>
internal static class SourceMarkup
{
	#region Data
	/// <summary>
	/// End of the mark of an error.
	/// </summary>
	private const string ErrorEnd = "|}";

	/// <summary>
	/// Character that ends the code of an error after the start of its mark.
	/// </summary>
	private const char ErrorIdEnd = ':';

	/// <summary>
	/// Start of the mark of an error, followed by its code and <see cref="ErrorIdEnd" />.
	/// </summary>
	private const string ErrorStart = "{|";

	/// <summary>
	/// End of the mark of a place.
	/// </summary>
	private const string SpanEnd = "|]";

	/// <summary>
	/// Start of the mark of a place.
	/// </summary>
	private const string SpanStart = "[|";
	#endregion

	#region Methods
	/// <summary>
	/// Takes the marks out of a sample; a mark without its pair throws <see cref="ArgumentException" />.
	/// </summary>
	public static MarkedSource Parse(string markup)
	{
		StringBuilder text = new();

		Stack<int> spanStarts = [];

		Stack<MarkedError> openErrors = [];

		List<TextSpan> spans = [];

		List<MarkedError> errors = [];

		int position = 0;

		while (position < markup.Length)
		{
			if (IsAt(markup, position, SpanStart))
			{
				spanStarts.Push(text.Length);

				position += SpanStart.Length;
			}
			else if (IsAt(markup, position, ErrorStart))
			{
				int idStart = position + ErrorStart.Length;

				int idEnd = markup.IndexOf(ErrorIdEnd, idStart, StringComparison.Ordinal);

				if (idEnd < 0)
				{
					throw new ArgumentException($"The mark of an error at {position} has no code.", nameof(markup));
				}

				openErrors.Push(new(markup[idStart..idEnd], new TextSpan(text.Length, 0)));

				position = idEnd + 1;
			}
			else if (IsAt(markup, position, SpanEnd))
			{
				if (!spanStarts.TryPop(out int start))
				{
					throw new ArgumentException($"The end of a place at {position} has no start.", nameof(markup));
				}

				spans.Add(TextSpan.FromBounds(start, text.Length));

				position += SpanEnd.Length;
			}
			else if (IsAt(markup, position, ErrorEnd))
			{
				if (!openErrors.TryPop(out MarkedError? error))
				{
					throw new ArgumentException($"The end of an error at {position} has no start.", nameof(markup));
				}

				errors.Add(error with { Span = TextSpan.FromBounds(error.Span.Start, text.Length) });

				position += ErrorEnd.Length;
			}
			else
			{
				text.Append(markup[position]);

				position++;
			}
		}

		if (spanStarts.Count > 0 || openErrors.Count > 0)
		{
			throw new ArgumentException("A mark has no end.", nameof(markup));
		}

		return new()
		{
			Errors = [.. errors.OrderBy(static x => x.Span.Start)],
			Spans = [.. spans.OrderBy(static x => x.Start)],
			Text = text.ToString()
		};
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a text holds a token at a position.
	/// </summary>
	private static bool IsAt(
		string text,
		int position,
		string token)
	{
		return text
			.AsSpan(position)
			.StartsWith(token, StringComparison.Ordinal);
	}
	#endregion
}
