using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Reads an attribute value as a markup extension by the grammar of XAML Styler: a literal runs to a comma or to the
/// closing brace, keeps its quotes, and a positional argument never follows a named one.
/// </summary>
internal static class MarkupExtensionParser
{
	#region Data
	/// <summary>
	/// Characters skipped between the parts of a markup extension.
	/// </summary>
	private static readonly char[] Whitespace = [' ', '\t', '\r', '\n', '\v'];
	#endregion

	#region Methods
	/// <summary>
	/// Reads a whole value, its line ends and tabs already turned into spaces; <see langword="null" /> when the value is
	/// no markup extension.
	/// </summary>
	public static MarkupExtension? Parse(string value)
	{
		int position = 0;

		MarkupExtension? extension = ReadExtension(value, ref position);

		return extension is not null && SkipWhitespace(value, position) == value.Length ? extension : null;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads one argument: a named one when a member name and <c>=</c> start it, a positional one otherwise.
	/// </summary>
	private static MarkupExtensionArgument? ReadArgument(
		string text,
		ref int position,
		bool followsNamed)
	{
		position = SkipWhitespace(text, position);

		int nameEnd = position;

		string? name = ReadToken(text, ref nameEnd, isMemberName: true);

		int afterName = SkipWhitespace(text, nameEnd);

		if (name is not null && afterName < text.Length && text[afterName] == '=')
		{
			position = afterName + 1;

			return ReadValue(text, ref position, name);
		}

		return followsNamed ? null : ReadValue(text, ref position, name: null);
	}

	/// <summary>
	/// Reads a markup extension from its opening brace to its closing one.
	/// </summary>
	private static MarkupExtension? ReadExtension(string text, ref int position)
	{
		position = SkipWhitespace(text, position);

		if (position >= text.Length || text[position] != '{')
		{
			return null;
		}

		position = SkipWhitespace(text, position + 1);

		int typeStart = position;

		while (position < text.Length && text[position] is not ('\n' or '\r' or ' ' or '}'))
		{
			position++;
		}

		if (position == typeStart || position >= text.Length)
		{
			return null;
		}

		string typeName = text[typeStart..position];

		List<MarkupExtensionArgument> arguments = [];

		position = SkipWhitespace(text, position);

		while (position < text.Length && text[position] != '}')
		{
			if (ReadArgument(text, ref position, arguments.Any(static x => x.Name is not null)) is not { } argument)
			{
				return null;
			}

			arguments.Add(argument);

			position = SkipWhitespace(text, position);

			if (position < text.Length && text[position] == ',')
			{
				position++;
			}
			else if (position >= text.Length || text[position] != '}')
			{
				return null;
			}
		}

		if (position >= text.Length)
		{
			return null;
		}

		position++;

		return new(typeName, [.. arguments]);
	}

	/// <summary>
	/// Reads a quoted token with its quotes, a backslash escaping the character after it.
	/// </summary>
	private static string? ReadQuoted(string text, ref int position)
	{
		char quote = text[position];

		for (int i = position + 1; i < text.Length; i++)
		{
			if (text[i] == quote)
			{
				string token = text[position..(i + 1)];

				position = i + 1;

				return token;
			}

			if (text[i] == '\\')
			{
				i++;
			}
		}

		return null;
	}

	/// <summary>
	/// Reads a member name or a literal: a quoted one, or the text up to a comma or the closing brace of its extension,
	/// trailing whitespace left out. A literal that meets <c>=</c> outside braces is none.
	/// </summary>
	private static string? ReadToken(
		string text,
		ref int position,
		bool isMemberName)
	{
		if (position >= text.Length)
		{
			return null;
		}

		if (text[position] is '"' or '\'')
		{
			return ReadQuoted(text, ref position);
		}

		return ReadUnquoted(text, ref position, isMemberName);
	}

	/// <summary>
	/// Reads an unquoted token; a literal may open with <c>{}</c>, which escapes the braces after it.
	/// </summary>
	private static string? ReadUnquoted(
		string text,
		ref int position,
		bool isMemberName)
	{
		int start = position;

		int current = position;

		if (text[current] == '{')
		{
			if (isMemberName || current + 1 >= text.Length || text[current + 1] != '}')
			{
				return null;
			}

			current += 2;
		}

		int braces = 0;

		int lastNonWhitespace = current;

		while (current < text.Length)
		{
			char c = text[current];

			if (c == '{')
			{
				braces++;
			}
			else if ((c == '}' && --braces < 0) || (c == ',' && braces == 0))
			{
				return TakeToken(text, ref position, start, lastNonWhitespace);
			}
			else if (c == '=' && braces == 0)
			{
				return isMemberName ? TakeToken(text, ref position, start, lastNonWhitespace) : null;
			}

			if (c == '\\')
			{
				current++;
			}

			current++;

			if (!char.IsWhiteSpace(c))
			{
				lastNonWhitespace = current;
			}
		}

		return null;
	}

	/// <summary>
	/// Reads the value of an argument: a nested markup extension or a literal.
	/// </summary>
	private static MarkupExtensionArgument? ReadValue(
		string text,
		ref int position,
		string? name)
	{
		position = SkipWhitespace(text, position);

		bool isExtension = position + 1 < text.Length && text[position] == '{' && text[position + 1] != '}';

		if (isExtension)
		{
			return ReadExtension(text, ref position) is { } extension
				? new() { Extension = extension, Literal = null, Name = name }
				: null;
		}

		return ReadToken(text, ref position, isMemberName: false) is { } literal
			? new() { Extension = null, Literal = literal, Name = name }
			: null;
	}

	/// <summary>
	/// Moves past whitespace and returns the first index after it.
	/// </summary>
	private static int SkipWhitespace(string text, int position)
	{
		while (position < text.Length && Whitespace.Contains(text[position]))
		{
			position++;
		}

		return position;
	}

	/// <summary>
	/// Takes a token that ends at the last character that is no whitespace; <see langword="null" /> when it is empty.
	/// </summary>
	private static string? TakeToken(
		string text,
		ref int position,
		int start,
		int end)
	{
		if (end <= start)
		{
			return null;
		}

		position = end;

		return text[start..end];
	}
	#endregion
}
