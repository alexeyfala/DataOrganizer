using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The layout XAML Styler gives markup: tags and texts indented with tabs by depth, attributes on the line of their
/// element or one per line, the bracket right after the last attribute, an element without content closed by itself,
/// and lines that end with no spaces.
/// </summary>
internal static class XamlStylerLayoutRules
{
	#region Data
	/// <summary>
	/// Elements whose inline children XAML Styler keeps where they stand on a line, matched by a part of the name.
	/// </summary>
	private static readonly string[] InlineCollections = ["TextBlock", "RichTextBlock", "Paragraph", "Run", "Span", "InlineUIContainer", "AnchoredBlock"];

	/// <summary>
	/// Inline elements, matched by a part of the name.
	/// </summary>
	private static readonly string[] InlineTypes = ["Paragraph", "Run", "Span", "InlineUIContainer", "AnchoredBlock", "Hyperlink", "Bold", "Italic", "Underline", "LineBreak"];
	#endregion

	#region Methods
	/// <summary>
	/// Tells whether XAML Styler puts each attribute of an element on a line of its own.
	/// </summary>
	public static bool BreaksAttributes(MarkupNode element, XamlStylerSettings settings)
	{
		return element.Attributes.Length > settings.AttributesTolerance
			&& !XamlStylerNameList.Split(settings.NewlineExemptionElements).Contains(element.Name);
	}

	/// <summary>
	/// Names each setting of the layout whose value these rules do not follow.
	/// </summary>
	public static string[] FindUnsupportedSettings(XamlStylerSettings settings)
	{
		return XamlStylerSettingsFile.FindUnsupported(
			new()
			{
				Key = nameof(settings.AttributeIndentation),
				Supported = 0,
				Value = settings.AttributeIndentation
			},
			new()
			{
				Key = nameof(settings.FirstLineAttributes),
				Supported = string.Empty,
				Value = settings.FirstLineAttributes
			},
			new()
			{
				Key = nameof(settings.IndentWithTabs),
				Supported = true,
				Value = settings.IndentWithTabs
			},
			new()
			{
				Key = nameof(settings.KeepFirstAttributeOnSameLine),
				Supported = false,
				Value = settings.KeepFirstAttributeOnSameLine
			},
			new()
			{
				Key = nameof(settings.MaxAttributesPerLine),
				Supported = 1,
				Value = settings.MaxAttributesPerLine
			},
			new()
			{
				Key = nameof(settings.PutEndingBracketOnNewLine),
				Supported = false,
				Value = settings.PutEndingBracketOnNewLine
			},
			new()
			{
				Key = nameof(settings.RemoveEndingTagOfEmptyElement),
				Supported = true,
				Value = settings.RemoveEndingTagOfEmptyElement
			},
			new()
			{
				Key = nameof(settings.RootElementLineBreakRule),
				Supported = "Default",
				Value = settings.RootElementLineBreakRule
			},
			new()
			{
				Key = nameof(settings.SpaceBeforeClosingSlash),
				Supported = true,
				Value = settings.SpaceBeforeClosingSlash
			},
			new()
			{
				Key = nameof(settings.SuppressProcessing),
				Supported = false,
				Value = settings.SuppressProcessing
			});
	}

	/// <summary>
	/// Finds the places of a markup source whose layout differs from the one XAML Styler gives it.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text, XamlStylerSettings settings)
	{
		Stack<OpenElement> open = new();

		open.Push(new() { IsBroken = false, IsPreservingSpace = false, Node = null });

		foreach (MarkupNode node in MarkupSourceReader.Read(text))
		{
			OpenElement current = open.Peek();

			switch (node.Kind)
			{
				case XmlNodeType.Element:
					foreach (MarkupViolation violation in CheckElement(text, node, current, settings))
					{
						yield return violation;
					}

					if (!node.IsEmptyElement)
					{
						open.Push(new()
						{
							IsBroken = BreaksAttributes(node, settings),
							IsPreservingSpace = PreservesSpace(node, current),
							Node = node
						});
					}

					break;

				case XmlNodeType.EndElement:
					foreach (MarkupViolation violation in CheckEnd(text, open.Pop(), node))
					{
						yield return violation;
					}

					break;

				case XmlNodeType.Text:
					current.HasSingleLineText = true;

					current.HasMultiLineText |= node.Value.Contains('\n', StringComparison.Ordinal);

					current.Texts.Add(node);
					break;

				case XmlNodeType.CDATA:
					current.HasSingleLineText = true;
					break;

				case XmlNodeType.Comment or XmlNodeType.ProcessingInstruction:
					current.HasMixedContent = true;
					break;

				case XmlNodeType.Whitespace:
					foreach (MarkupViolation violation in CheckWhitespace(text, node, current))
					{
						yield return violation;
					}

					break;
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Checks the start tag of an element: its indentation, the place of each attribute and the closing bracket.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckElement(
		string text,
		MarkupNode element,
		OpenElement parent,
		XamlStylerSettings settings)
	{
		parent.HasMixedContent = true;

		if (!parent.IsPreservingSpace)
		{
			string name = parent.Node?.Name ?? string.Empty;

			bool isInline = InlineCollections.Any(name.Contains) && InlineTypes.Any(element.Name.Contains);

			string prefix = MarkupSourceReader.GetLinePrefix(text, element.Offset);

			parent.IsSignificantWhitespace = isInline;

			if ((!isInline || IsBlank(prefix)) && prefix != Tabs(element.Depth))
			{
				yield return new(element.Line, $"<{element.Name}> at the start of a line after {MarkupIndentation.Describe(element.Depth)}");
			}
		}

		bool isBroken = BreaksAttributes(element, settings);

		int previousEnd = element.Offset + 1 + element.Name.Length;

		foreach (MarkupAttribute attribute in element.Attributes)
		{
			string gap = text[previousEnd..attribute.Offset].Replace("\r", string.Empty, StringComparison.Ordinal);

			if (isBroken && gap != $"\n{Tabs(element.Depth + 1)}")
			{
				yield return new(attribute.Line, $"{attribute.Name} at the start of a line after {MarkupIndentation.Describe(element.Depth + 1)}");
			}
			else if (!isBroken && gap != " ")
			{
				yield return new(attribute.Line, $"{attribute.Name} after one space on the line of <{element.Name}>");
			}

			if (text[attribute.Offset..attribute.ValueOffset] != $"{attribute.Name}=\"")
			{
				yield return new(attribute.Line, $"{attribute.Name}=\" with no spaces around = and the value in double quotes");
			}

			previousEnd = attribute.End;
		}

		string closing = element.IsEmptyElement ? " />" : ">";

		if (text[previousEnd..element.End] != closing)
		{
			bool hasAttributes = element.Attributes.Length > 0;

			int line = hasAttributes ? GetLastLine(text, element.Attributes[^1]) : element.Line;

			string after = hasAttributes ? element.Attributes[^1].Name : $"<{element.Name}";

			yield return new(line, $"\"{closing}\" right after {after}");
		}
	}

	/// <summary>
	/// Checks the end of an element: an element without content closes itself, a short text stays on the line of its
	/// tags, other content and the end tag take lines of their own.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckEnd(
		string text,
		OpenElement element,
		MarkupNode end)
	{
		string prefix = MarkupSourceReader.GetLinePrefix(text, end.Offset);

		if (element.IsPreservingSpace || (element.IsSignificantWhitespace && !IsBlank(prefix)) || element.Node is not { } start)
		{
			yield break;
		}

		if (!element.HasMixedContent && !element.HasSingleLineText && !element.HasMultiLineText)
		{
			yield return new(start.Line, $"<{start.Name} /> with no end tag, as the element holds nothing");

			yield break;
		}

		if (element.HasSingleLineText && !element.HasMultiLineText && !element.HasMixedContent && !element.IsBroken)
		{
			string content = text[start.End..end.Offset];

			if (content != content.Trim())
			{
				yield return new(start.Line, $"<{start.Name}>, its text and </{start.Name}> on one line, with no spaces around the text");
			}

			yield break;
		}

		foreach (MarkupNode textNode in element.Texts)
		{
			foreach (MarkupViolation violation in CheckText(text, textNode))
			{
				yield return violation;
			}
		}

		if (prefix != Tabs(end.Depth))
		{
			yield return new(end.Line, $"</{end.Name}> at the start of a line after {MarkupIndentation.Describe(end.Depth)}");
		}
	}

	/// <summary>
	/// Checks that each line of a text that does not share the line of its tags starts after the tabs of its depth.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckText(string text, MarkupNode textNode)
	{
		string[] lines = text[textNode.Offset..textNode.End].Split('\n');

		for (int i = 0; i < lines.Length; i++)
		{
			string trimmed = lines[i].Trim();

			string line = (i == 0 ? MarkupSourceReader.GetLinePrefix(text, textNode.Offset) : string.Empty) + lines[i].TrimEnd('\r');

			if (trimmed.Length > 0 && line != Tabs(textNode.Depth) + trimmed)
			{
				yield return new(textNode.Line + i, $"\"{trimmed}\" at the start of a line after {MarkupIndentation.Describe(textNode.Depth)}");
			}
		}
	}

	/// <summary>
	/// Checks that the lines a whitespace between nodes ends, and the lines at the end of the source, hold no spaces or
	/// tabs.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckWhitespace(
		string text,
		MarkupNode whitespace,
		OpenElement parent)
	{
		bool hasLineEnd = whitespace.Value.Contains('\n', StringComparison.Ordinal);

		if (hasLineEnd)
		{
			parent.IsSignificantWhitespace = false;
		}

		if (!hasLineEnd || parent.IsPreservingSpace)
		{
			yield break;
		}

		string[] lines = text[whitespace.Offset..whitespace.End].Split('\n');

		// The last line holds the indentation of the next node, unless the source ends there.
		int lineCount = whitespace.End == text.Length ? lines.Length : lines.Length - 1;

		for (int i = 0; i < lineCount; i++)
		{
			if (lines[i].TrimEnd('\r').Length > 0)
			{
				yield return new(whitespace.Line + i, "the line ends with no spaces or tabs");
			}
		}
	}

	/// <summary>
	/// Gets the line on which an attribute ends.
	/// </summary>
	private static int GetLastLine(string text, MarkupAttribute attribute) => attribute.Line + text[attribute.Offset..attribute.End].Count(static x => x == '\n');

	/// <summary>
	/// Tells whether the text before a node on its line holds only spaces and tabs.
	/// </summary>
	private static bool IsBlank(string prefix) => prefix.All(static x => x is ' ' or '\t');

	/// <summary>
	/// Tells whether the content of an element keeps its whitespace: <c>xml:space</c> on the element, or else its parent.
	/// </summary>
	private static bool PreservesSpace(MarkupNode element, OpenElement parent)
	{
		MarkupAttribute? space = element.Attributes.FirstOrDefault(static x => x.Name.Equals("xml:space", StringComparison.OrdinalIgnoreCase));

		return space is null ? parent.IsPreservingSpace : space.Value == "preserve";
	}

	/// <summary>
	/// Gets the indentation of a depth.
	/// </summary>
	private static string Tabs(int depth) => new('\t', depth);
	#endregion

	#region Nested Types
	/// <summary>
	/// An element whose end tag is still ahead, with what XAML Styler has learned of its content so far.
	/// </summary>
	private sealed class OpenElement
	{
		#region Properties
		/// <summary>
		/// Whether the element holds a child element, a comment or an instruction.
		/// </summary>
		public bool HasMixedContent { get; set; }

		/// <summary>
		/// Whether the element holds a text that spans lines.
		/// </summary>
		public bool HasMultiLineText { get; set; }

		/// <summary>
		/// Whether the element holds a text.
		/// </summary>
		public bool HasSingleLineText { get; set; }

		/// <summary>
		/// Whether each attribute of the element takes a line of its own.
		/// </summary>
		public required bool IsBroken { get; init; }

		/// <summary>
		/// Whether the content of the element keeps its whitespace.
		/// </summary>
		public required bool IsPreservingSpace { get; init; }

		/// <summary>
		/// Whether the last child was an inline element that kept its place on the line.
		/// </summary>
		public bool IsSignificantWhitespace { get; set; }

		/// <summary>
		/// The start tag; <see langword="null" /> for the document around the root element.
		/// </summary>
		public required MarkupNode? Node { get; init; }

		/// <summary>
		/// Texts of the element.
		/// </summary>
		public List<MarkupNode> Texts { get; } = [];
		#endregion
	}
	#endregion
}
