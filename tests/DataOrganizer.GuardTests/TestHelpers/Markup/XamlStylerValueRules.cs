using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// How XAML Styler writes plain attribute values and comments: a value on one line, <c>&gt;</c> written as it is,
/// thicknesses with commas; a comment padded on one line, on lines of their own when it spans lines, a region marker
/// as it is.
/// </summary>
internal static partial class XamlStylerValueRules
{
	#region Methods
	/// <summary>
	/// Names each setting of values and comments whose value these rules do not follow.
	/// </summary>
	public static string[] FindUnsupportedSettings(XamlStylerSettings settings)
	{
		return XamlStylerSettingsFile.FindUnsupported(new SettingCheck
		{
			Key = nameof(settings.ThicknessSeparator),
			Supported = "Comma",
			Value = settings.ThicknessSeparator
		});
	}

	/// <summary>
	/// Finds the plain attribute values and the comments of a markup source that XAML Styler writes otherwise.
	/// </summary>
	public static IEnumerable<MarkupViolation> FindViolations(string text, XamlStylerSettings settings)
	{
		string[] thicknessNames = XamlStylerNameList.Split(settings.ThicknessAttributes);

		foreach (MarkupNode node in MarkupSourceReader.Read(text))
		{
			IEnumerable<MarkupViolation> violations = node.Kind switch
			{
				XmlNodeType.Element => node.Attributes.SelectMany(x => CheckValue(text, x, thicknessNames)),
				XmlNodeType.Comment => CheckComment(text, node, settings.CommentPadding),
				_ => []
			};

			foreach (MarkupViolation violation in violations)
			{
				yield return violation;
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Checks a comment against the lines XAML Styler writes for it, a comment with tags inside left as it is.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckComment(
		string text,
		MarkupNode comment,
		int padding)
	{
		string content = comment.Value;

		if (content.Contains('<', StringComparison.Ordinal) && content.Contains('>', StringComparison.Ordinal))
		{
			yield break;
		}

		string indentation = new('\t', comment.Depth);

		string[] expected = content switch
		{
			_ when content.Contains("#region", StringComparison.Ordinal) || content.Contains("#endregion", StringComparison.Ordinal)
				=> [$"{indentation}<!--{content.Trim()}-->"],
			_ when content.Contains('\n', StringComparison.Ordinal) =>
			[
				$"{indentation}<!--",
				.. content
					.Trim()
					.Split('\n')
					.Select(x => $"{indentation}\t{x.Trim()}"),
				$"{indentation}-->"
			],
			_ => [$"{indentation}<!--{new string(' ', padding)}{content.Trim()}{new string(' ', padding)}-->"]
		};

		string[] actual = (MarkupSourceReader.GetLinePrefix(text, comment.Offset) + text[comment.Offset..comment.End])
			.Replace("\r", string.Empty, StringComparison.Ordinal)
			.Split('\n');

		int differs = Enumerable
			.Range(0, Math.Max(actual.Length, expected.Length))
			.FirstOrDefault(i => i >= actual.Length || i >= expected.Length || actual[i] != expected[i], -1);

		if (differs >= 0)
		{
			string line = expected[Math.Min(differs, expected.Length - 1)];

			string words = line.TrimStart('\t');

			yield return new(comment.Line + differs, $"{MarkupIndentation.Describe(line.Length - words.Length)}, then {(words.Length > 0 ? words : "nothing")}");
		}
	}

	/// <summary>
	/// Checks a plain attribute value: one line, <c>&gt;</c> written as it is, a thickness with commas.
	/// </summary>
	private static IEnumerable<MarkupViolation> CheckValue(
		string text,
		MarkupAttribute attribute,
		string[] thicknessNames)
	{
		string value = text[attribute.ValueOffset..(attribute.End - 1)];

		if (XamlStylerMarkupExtensionRules.ParseValue(value) is not null)
		{
			yield break;
		}

		if (value.Contains('\n', StringComparison.Ordinal) || value.Contains('\t', StringComparison.Ordinal))
		{
			yield return new(attribute.Line, $"{attribute.Name} with its value on one line");
		}

		if (value.Contains("&gt;", StringComparison.Ordinal))
		{
			yield return new(attribute.Line, $"{attribute.Name} with > in place of &gt;");
		}

		string localName = attribute.Name[(attribute.Name.IndexOf(':', StringComparison.Ordinal) + 1)..];

		if (thicknessNames.Any(x => XamlStylerNameList.IsMatch(x, localName))
			&& FormatThickness(attribute.Value) is { } thickness
			&& thickness != attribute.Value)
		{
			yield return new(attribute.Line, $"{attribute.Name}=\"{thickness}\"");
		}
	}

	/// <summary>
	/// Writes a thickness of one, two or four lengths with commas between them; <see langword="null" /> for a value that
	/// is no such thickness.
	/// </summary>
	private static string? FormatThickness(string value)
	{
		Match match = new[] { OneLengthRegex(), TwoLengthsRegex(), FourLengthsRegex() }
			.Select(x => x.Match(value))
			.FirstOrDefault(static x => x.Success, Match.Empty);

		return match.Success
			? string.Join(',', match.Groups.Cast<Group>().Skip(1).Select(static x => x.Value))
			: null;
	}

	/// <summary>
	/// Matches a thickness of four lengths.
	/// </summary>
	[GeneratedRegex(@"^\s*(?<c1>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*[ ,]\s*(?<c2>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*[ ,]\s*(?<c3>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*[ ,]\s*(?<c4>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*$")]
	private static partial Regex FourLengthsRegex();

	/// <summary>
	/// Matches a thickness of one length.
	/// </summary>
	[GeneratedRegex(@"^\s*(?<c1>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*$")]
	private static partial Regex OneLengthRegex();

	/// <summary>
	/// Matches a thickness of two lengths.
	/// </summary>
	[GeneratedRegex(@"^\s*(?<c1>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*[ ,]\s*(?<c2>[+-]?\d*\.?\d+(?:px|in|cm|pt)?)\s*$")]
	private static partial Regex TwoLengthsRegex();
	#endregion
}
