using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// Writes text for Markdown so that the preview of Visual Studio shows it as written.
/// </summary>
internal static partial class MarkdownText
{
	#region Methods
	/// <summary>
	/// Gives a text as code; the fence is longer than any run of backticks inside, as in the generic name List`1.
	/// </summary>
	public static string Code(string text)
	{
		int longest = BackticksRegex().Matches(text).Select(static x => x.Length).DefaultIfEmpty(0).Max();

		string fence = new('`', longest + 1);

		string code = text.StartsWith('`', StringComparison.Ordinal) || text.EndsWith('`', StringComparison.Ordinal)
			? $" {text} "
			: text;

		return $"{fence}{code}{fence}";
	}

	/// <summary>
	/// Gives plain text escaped for Markdown, so it shows as written.
	/// </summary>
	public static string Escape(string text)
	{
		return MarkdownSignRegex().Replace(text, @"\$&");
	}

	/// <summary>
	/// Gives a link to a file of the repository.
	/// </summary>
	/// <param name="text">Plain text of the link.</param>
	/// <param name="rootLink">Path from the folder of the document to the root of the repository.</param>
	/// <param name="path">Path of the file from the root of the repository, with a slash between folders.</param>
	public static string LinkToFile(
		string text,
		string rootLink,
		string path)
	{
		string target = string.Join('/', path.Split('/').Select(Uri.EscapeDataString));

		return $"[{Escape(text)}]({rootLink}{target})";
	}
	#endregion

	#region Helpers
	/// <summary>
	/// A run of backticks.
	/// </summary>
	[GeneratedRegex("`+")]
	private static partial Regex BackticksRegex();

	/// <summary>
	/// Signs that Markdown escapes: those of its syntax anywhere; any sign that starts a word, and a colon or a dash
	/// right after the first letter of a word, as the preview of Visual Studio turns a word that starts as :) or ->
	/// into an emoji.
	/// </summary>
	[GeneratedRegex(@"[\\`*_\[\]{<>|~&]|(?<=^|\s)[!-/:-@\[-`{-~]|(?<=(?:^|\s)[A-Za-z0-9])[:-]")]
	private static partial Regex MarkdownSignRegex();
	#endregion
}
