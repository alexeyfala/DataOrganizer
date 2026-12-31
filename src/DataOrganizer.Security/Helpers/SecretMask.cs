using DataOrganizer.Shared.Constants;
using System;
using System.Linq;

namespace DataOrganizer.Security.Helpers;

/// <summary>
/// Hides a value on screen without telling its length.
/// </summary>
public static class SecretMask
{
	#region Properties
	/// <summary>
	/// Text shown in place of every hidden value, whatever its length.
	/// </summary>
	public static string Text { get; } = string.Concat(Enumerable.Repeat(Glyphs.DarkShade, 8));
	#endregion

	#region Methods
	/// <summary>
	/// Returns the text shown for a value: the mask while the value is hidden and not empty, the value itself otherwise.
	/// </summary>
	public static string? Apply(string? value, bool isHidden)
	{
		if (!isHidden || string.IsNullOrEmpty(value))
		{
			return value;
		}

		return Text;
	}

	/// <summary>
	/// Returns <paramref name="text" /> with every mask in it replaced by <paramref name="replacement" />.
	/// </summary>
	public static string? Replace(string? text, string replacement)
	{
		return text?.Replace(
			Text,
			replacement,
			StringComparison.Ordinal);
	}
	#endregion
}
