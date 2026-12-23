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
	/// Cuts <paramref name="value" /> to <paramref name="maxLength" /> characters and ends a cut text with <c>...</c>.
	/// </summary>
	public static string Truncate(this string value, int maxLength)
	{
		return value[..Math.Min(value.Length, maxLength)] + (value.Length > maxLength ? "..." : string.Empty);
	}

	/// <summary>
	/// Wraps the string in quotes if necessary.
	/// </summary>
	/// <remarks>
	/// This method should be used when wrapping paths to file system entries that may contain spaces.
	/// </remarks>
	internal static string SurroundWithQuotesIfNeeded(this string value)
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
	#endregion

	#region Helpers
	/// <summary>
	/// Matches an HTML color: <c>#</c> followed by six or eight hex digits.
	/// </summary>
	[GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
	private static partial Regex HtmlColorRegex();
	#endregion
}
