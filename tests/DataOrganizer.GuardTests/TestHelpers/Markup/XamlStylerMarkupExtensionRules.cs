using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// The layout XAML Styler gives a markup extension in an attribute: one line in an element whose attributes share a
/// line, one argument per line aligned with spaces under the first in an element whose attributes take a line each.
/// </summary>
internal static class XamlStylerMarkupExtensionRules
{
	#region Methods
	/// <summary>
	/// Names each setting of markup extensions whose value these rules do not follow.
	/// </summary>
	public static string[] FindUnsupportedSettings(XamlStylerSettings settings)
	{
		return XamlStylerSettingsFile.FindUnsupported(
			new()
			{
				Key = nameof(settings.AttributeIndentationStyle),
				Supported = "Spaces",
				Value = settings.AttributeIndentationStyle
			},
			new()
			{
				Key = nameof(settings.FormatMarkupExtension),
				Supported = true,
				Value = settings.FormatMarkupExtension
			});
	}

	/// <summary>
	/// Finds the attributes of a markup source whose markup extension differs from the layout of XAML Styler, each at
	/// its first line that differs.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text, XamlStylerSettings settings)
	{
		string[] singleLineTypes = XamlStylerNameList.Split(settings.NoNewLineMarkupExtensions);

		foreach (MarkupNode element in MarkupSourceReader.Read(text).Where(static x => x.Kind == XmlNodeType.Element))
		{
			bool isBroken = XamlStylerLayoutRules.BreaksAttributes(element, settings);

			foreach (MarkupAttribute attribute in element.Attributes)
			{
				string value = text[attribute.ValueOffset..(attribute.End - 1)];

				if (ParseValue(value) is not { } extension)
				{
					continue;
				}

				string[] expected = isBroken
					? MarkupExtensionFormatter.FormatLines(extension, singleLineTypes)
					: [MarkupExtensionFormatter.FormatSingleLine(extension)];

				if (FindFirstDifference(value, expected, element.Depth + 1, attribute.Name) is { } violation)
				{
					yield return violation with { Line = attribute.Line + violation.Line };
				}
			}
		}
	}

	/// <summary>
	/// Reads the value of an attribute as a markup extension, as XAML Styler reads it after XML turned its line ends
	/// and tabs into spaces; <see langword="null" /> when the value is no markup extension.
	/// </summary>
	public static MarkupExtension? ParseValue(string value)
	{
		if (!value.Contains('{', StringComparison.Ordinal))
		{
			return null;
		}

		string normalized = value
			.Replace("\r\n", " ", StringComparison.Ordinal)
			.Replace('\r', ' ')
			.Replace('\n', ' ')
			.Replace('\t', ' ');

		return MarkupExtensionParser.Parse(normalized);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Compares the lines of a value with the lines XAML Styler writes; the line of the result counts from the line of
	/// the attribute.
	/// </summary>
	private static MarkupViolation? FindFirstDifference(
		string value,
		string[] expected,
		int depth,
		string name)
	{
		string[] actual = value
			.Replace("\r", string.Empty, StringComparison.Ordinal)
			.Split('\n');

		int spaces = name.Length + 2;

		for (int i = 0; i < Math.Max(actual.Length, expected.Length); i++)
		{
			string? expectedLine = i < expected.Length ? expected[i] : null;

			string? actualLine = i < actual.Length ? actual[i] : null;

			string indentation = i == 0 ? string.Empty : new string('\t', depth) + new string(' ', spaces);

			if (expectedLine is not null && actualLine == indentation + expectedLine)
			{
				continue;
			}

			if (expectedLine is null)
			{
				return new(i - 1, $"{expected[^1].TrimStart(' ')}\" at the end of the value");
			}

			string closing = i == expected.Length - 1 ? "\"" : string.Empty;

			string words = expectedLine.TrimStart(' ');

			return new(i, i == 0
				? $"{name}=\"{expectedLine}{closing}"
				: $"{MarkupIndentation.Describe(depth, spaces + expectedLine.Length - words.Length)}, then {words}{closing}");
		}

		return null;
	}
	#endregion
}
