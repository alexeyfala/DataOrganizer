using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads the nodes of a markup source with their places in its text.
/// </summary>
internal static class MarkupSourceReader
{
	#region Methods
	/// <summary>
	/// Gets the text of the line of an index up to that index.
	/// </summary>
	public static string GetLinePrefix(string text, int index)
	{
		int lineStart = index == 0 ? 0 : text.LastIndexOf('\n', index - 1, StringComparison.Ordinal) + 1;

		return text[lineStart..index];
	}

	/// <summary>
	/// Reads the nodes of a markup source in the order of its text.
	/// </summary>
	public static IEnumerable<MarkupNode> Read(string text)
	{
		int[] lineStarts = [0, .. text.Index().Where(static x => x.Item == '\n').Select(static x => x.Index + 1)];

		using XmlReader reader = XmlReader.Create(new StringReader(text));

		IXmlLineInfo lineInfo = (IXmlLineInfo)reader;

		while (reader.Read())
		{
			int line = lineInfo.LineNumber;

			int position = lineStarts[line - 1] + lineInfo.LinePosition - 1;

			yield return reader.NodeType switch
			{
				XmlNodeType.Element => ReadElement(reader, text, lineStarts, line, position),
				XmlNodeType.EndElement => CreateNode(reader, line, position - 2, text.IndexOf('>', position, StringComparison.Ordinal) + 1),
				XmlNodeType.Comment => CreateNode(reader, line, position - 4, text.IndexOf("-->", position, StringComparison.Ordinal) + 3),
				XmlNodeType.Text or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace => CreateNode(
					reader,
					line,
					position,
					FindTextEnd(text, position)),
				_ => CreateNode(reader, line, position, position)
			};
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a node without attributes at the place of the reader.
	/// </summary>
	private static MarkupNode CreateNode(
		XmlReader reader,
		int line,
		int offset,
		int end)
	{
		return new()
		{
			Attributes = [],
			Depth = reader.Depth,
			End = end,
			IsEmptyElement = false,
			Kind = reader.NodeType,
			Line = line,
			Name = reader.NodeType == XmlNodeType.EndElement ? reader.Name : string.Empty,
			Offset = offset,
			Value = reader.Value
		};
	}

	/// <summary>
	/// Finds the end of a text: the start of the next tag, or the end of the source.
	/// </summary>
	private static int FindTextEnd(string text, int position)
	{
		int next = text.IndexOf('<', position, StringComparison.Ordinal);

		return next < 0 ? text.Length : next;
	}

	/// <summary>
	/// Reads the element the reader stands on with its attributes, and leaves the reader on the element.
	/// </summary>
	private static MarkupNode ReadElement(
		XmlReader reader,
		string text,
		int[] lineStarts,
		int line,
		int position)
	{
		IXmlLineInfo lineInfo = (IXmlLineInfo)reader;

		string name = reader.Name;

		bool isEmpty = reader.IsEmptyElement;

		int depth = reader.Depth;

		List<MarkupAttribute> attributes = [];

		while (reader.MoveToNextAttribute())
		{
			int offset = lineStarts[lineInfo.LineNumber - 1] + lineInfo.LinePosition - 1;

			int quote = text.IndexOfAny(['"', '\''], offset);

			attributes.Add(new()
			{
				End = text.IndexOf(text[quote], quote + 1, StringComparison.Ordinal) + 1,
				Line = lineInfo.LineNumber,
				Name = reader.Name,
				Offset = offset,
				Value = reader.Value,
				ValueOffset = quote + 1
			});
		}

		reader.MoveToElement();

		int afterAttributes = attributes.Count > 0 ? attributes[^1].End : position + name.Length;

		return new()
		{
			Attributes = [.. attributes],
			Depth = depth,
			End = text.IndexOf('>', afterAttributes, StringComparison.Ordinal) + 1,
			IsEmptyElement = isEmpty,
			Kind = XmlNodeType.Element,
			Line = line,
			Name = name,
			Offset = position - 1,
			Value = string.Empty
		};
	}
	#endregion
}
