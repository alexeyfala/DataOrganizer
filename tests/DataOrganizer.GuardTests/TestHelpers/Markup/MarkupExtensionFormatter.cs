using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Markup;

/// <summary>
/// Writes a markup extension as XAML Styler writes it: on one line, or one argument per line aligned under the first.
/// </summary>
internal static class MarkupExtensionFormatter
{
	#region Methods
	/// <summary>
	/// Lays a markup extension out on the lines XAML Styler gives it in an element whose attributes take a line each,
	/// each line without the indentation before it; an extension of <paramref name="singleLineTypes" /> keeps one line.
	/// </summary>
	public static string[] FormatLines(MarkupExtension extension, IReadOnlyCollection<string> singleLineTypes)
	{
		return singleLineTypes.Contains(extension.TypeName)
			? [FormatSingleLine(extension)]
			: FormatMultiLine(extension, singleLineTypes);
	}

	/// <summary>
	/// Writes a markup extension on one line, its arguments separated by a comma and a space.
	/// </summary>
	public static string FormatSingleLine(MarkupExtension extension)
	{
		return extension.Arguments.Length == 0
			? $"{{{extension.TypeName}}}"
			: $"{{{extension.TypeName} {string.Join(", ", extension.Arguments.Select(FormatSingleLineArgument))}}}";
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Lays the arguments out one after another, each from a new line, a comma after each but the last.
	/// </summary>
	private static List<string> FormatArgumentLines(MarkupExtensionArgument[] arguments, IReadOnlyCollection<string> singleLineTypes)
	{
		List<string> lines = [];

		foreach (MarkupExtensionArgument argument in arguments)
		{
			if (lines.Count > 0)
			{
				lines[^1] += ",";
			}

			lines.AddRange(FormatMultiLineArgument(argument, singleLineTypes));
		}

		return lines;
	}

	/// <summary>
	/// Lays a markup extension out one argument per line, whatever its type, as XAML Styler does with the value of a
	/// named argument.
	/// </summary>
	private static string[] FormatMultiLine(MarkupExtension extension, IReadOnlyCollection<string> singleLineTypes)
	{
		return extension.Arguments.Length == 0
			? [$"{{{extension.TypeName}}}"]
			: Prefix($"{{{extension.TypeName} ", FormatArgumentLines(extension.Arguments, singleLineTypes), "}");
	}

	/// <summary>
	/// Lays one argument out: a named one behind its name, a nested positional extension by its own type.
	/// </summary>
	private static string[] FormatMultiLineArgument(MarkupExtensionArgument argument, IReadOnlyCollection<string> singleLineTypes)
	{
		if (argument.Name is not null)
		{
			string[] value = argument.Extension is { } extension ? FormatMultiLine(extension, singleLineTypes) : [argument.Literal!];

			return Prefix($"{argument.Name}=", value, string.Empty);
		}

		return argument.Extension is { } positional ? FormatLines(positional, singleLineTypes) : [argument.Literal!];
	}

	/// <summary>
	/// Writes one argument on one line.
	/// </summary>
	private static string FormatSingleLineArgument(MarkupExtensionArgument argument)
	{
		string value = argument.Extension is { } extension ? FormatSingleLine(extension) : argument.Literal!;

		return argument.Name is null ? value : $"{argument.Name}={value}";
	}

	/// <summary>
	/// Puts a prefix before the first line and as many spaces before the others, and a suffix after the last line.
	/// </summary>
	private static string[] Prefix(
		string prefix,
		IReadOnlyList<string> lines,
		string suffix)
	{
		string padding = new(' ', prefix.Length);

		string[] result = [.. lines.Select((line, index) => (index == 0 ? prefix : padding) + line)];

		result[^1] += suffix;

		return result;
	}
	#endregion
}
