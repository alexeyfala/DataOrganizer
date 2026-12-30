using Avalonia.Input;
using System;

namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Constants shared by the controls and the view models of the application.
/// </summary>
internal static class UiConstants
{
	#region Properties
	/// <summary>
	/// Keys that show the content search.
	/// </summary>
	public static KeyGesture ContentSearchGesture { get; } = new(Key.F, KeyModifiers.Shift | (OperatingSystem.IsMacOS()
		? KeyModifiers.Meta
		: KeyModifiers.Control));

	/// <summary>
	/// Keys that turn the case sensitivity of the content search on and off.
	/// </summary>
	public static KeyGesture MatchCaseGesture { get; } = CreateParameterGesture(Key.C);

	/// <summary>
	/// Share of the upper half of a split text that divides its height in the middle.
	/// </summary>
	public static double MiddleSplitShare => 0.5;

	/// <summary>
	/// Width of the strip kept free for a scroll bar that lies over the content.
	/// </summary>
	public static double ScrollBarGutter => 10.0;

	/// <summary>
	/// Delay in milliseconds for displaying the tip.
	/// </summary>
	public static int TipDelay => 400;

	/// <summary>
	/// Format of a tip with the keys of the command after its text.
	/// </summary>
	public static string TipWithKeysFormat => "{0} ({1})";

	/// <summary>
	/// Keys that turn the search for whole words on and off in the content search.
	/// </summary>
	public static KeyGesture WholeWordGesture { get; } = CreateParameterGesture(Key.W);
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the keys of a search parameter, as in Visual Studio and VS Code: Option with a letter types a character on
	/// macOS, so Command joins it there.
	/// </summary>
	private static KeyGesture CreateParameterGesture(Key key)
	{
		return new KeyGesture(key, OperatingSystem.IsMacOS()
			? KeyModifiers.Alt | KeyModifiers.Meta
			: KeyModifiers.Alt);
	}
	#endregion
}
