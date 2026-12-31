using Avalonia.Controls;
using Avalonia.Controls.Documents;
using DataOrganizer.UI.Dto;
using System;
using System.Text;

namespace DataOrganizer.UI.Extensions.Views;

/// <summary>
/// Relates the content of a text block to the text it was built from: a link takes one position in the content, however long
/// its address is.
/// </summary>
internal static class InlineCollectionExtensions
{
	#region Methods
	/// <summary>
	/// Returns where the content shows a piece of the text; a link that the piece touches is taken whole.
	/// </summary>
	public static TextPlace FindShownPlace(this InlineCollection inlines, TextPlace place)
	{
		int start = FindPosition(
			inlines,
			place.Start,
			isEnd: false);

		int end = FindPosition(
			inlines,
			place.Start + place.Length,
			isEnd: true);

		return new(start, end - start);
	}

	/// <summary>
	/// Returns the text of the content between two positions, a link as its address.
	/// </summary>
	public static string GetText(
		this InlineCollection inlines,
		int start,
		int end)
	{
		StringBuilder builder = new();

		int position = 0;

		foreach (Inline inline in inlines)
		{
			string text = GetText(inline);

			int length = GetShownLength(inline);

			int from = Math.Max(start - position, 0);

			int to = Math.Min(end - position, length);

			if (from < to)
			{
				builder.Append(IsLink(inline) ? text : text[from..to]);
			}

			position += length;
		}

		return builder.ToString();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the position in the content of an offset into the text; one inside a link is the start of the link, or its end
	/// for the end of a piece.
	/// </summary>
	private static int FindPosition(
		InlineCollection inlines,
		int offset,
		bool isEnd)
	{
		int position = 0;

		foreach (Inline inline in inlines)
		{
			int length = GetText(inline).Length;

			// The end of a piece belongs to the element before it, where the piece ends.
			if (offset < length || (isEnd && offset == length))
			{
				if (!IsLink(inline))
				{
					return position + offset;
				}

				return isEnd ? position + GetShownLength(inline) : position;
			}

			offset -= length;

			position += GetShownLength(inline);
		}

		return position;
	}

	/// <summary>
	/// Returns the number of positions that an element takes in the content.
	/// </summary>
	private static int GetShownLength(Inline inline) => IsLink(inline) ? 1 : GetText(inline).Length;

	/// <summary>
	/// Returns the text that an element was built from.
	/// </summary>
	private static string GetText(Inline inline) => inline switch
	{
		Run { Text: { } text } => text,
		InlineUIContainer { Child: HyperlinkButton { Content: string address } } => address,
		_ => string.Empty
	};

	/// <summary>
	/// Whether an element is a link.
	/// </summary>
	private static bool IsLink(Inline inline) => inline is InlineUIContainer;
	#endregion
}
