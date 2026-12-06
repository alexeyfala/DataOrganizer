using System;
using System.Text.RegularExpressions;

namespace DataOrganizer.Shared.Extensions;

/// <summary>
/// Checks strings for the formats of a color and of a URI, quotes them where needed and truncates them.
/// </summary>
public static partial class StringExtensions
{
	#region Methods
	/// <summary>
	/// Determines whether a string is a valid Html color format.
	/// </summary>
	// Stryker disable once String : no stand-in for null is a color
	public static bool IsHtmlColorFormat(this string? value) => HtmlColorRegex().IsMatch(value ?? string.Empty);

	/// <summary>
	/// Determines whether a string is a valid <see cref="Uri" />.
	/// </summary>
	public static bool IsUriFormat(this string? value) => Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

	/// <summary>
	/// Wraps the string in quotes if necessary.
	/// </summary>
	/// <remarks>
	/// This method should be used when wrapping paths to file system entries that may contain spaces.
	/// </remarks>
	public static string SurroundWithQuotesIfNeeded(this string value)
	{
		const char quote = '"';

		if (!value.StartsWith(quote, StringComparison.Ordinal))
		{
			value = quote + value;
		}

		if (!value.EndsWith(quote, StringComparison.Ordinal))
		{
			value += quote;
		}

		return value;
	}

	/// <summary>
	/// Performs text trimming.
	/// </summary>
	/// <param name="value">Original string.</param>
	/// <param name="maxLength">Maximum length.</param>
	/// <param name="suffix">Placeholder suffix for the trimmed string (usually an ellipsis ...)</param>
	public static string Truncate(
		this string value,
		int maxLength,
		string suffix = "...")
	{
		return value[..Math.Min(value.Length, maxLength)] + (value.Length > maxLength ? suffix : string.Empty);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches an HTML color: <c>#</c> followed by six or eight hex digits.
	/// </summary>
	[GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
	private static partial Regex HtmlColorRegex();
	#endregion
}
