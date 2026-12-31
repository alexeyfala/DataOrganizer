namespace DataOrganizer.Shared.Constants;

/// <summary>
/// Single source of truth for display glyphs (emoji and symbol characters) shared across the UI.
/// Names follow the Unicode CLDR short name of each glyph where one exists.
/// </summary>
public static class Glyphs
{
	#region Data
	/// <summary>
	/// <c>&lt;/&gt;</c> — angle brackets around a slash, the conventional markup symbol.
	/// </summary>
	public const string AngleBracketSlash = "</>";

	/// <summary>
	/// B button (blood type).
	/// </summary>
	public const string BButton = "🅱️";

	/// <summary>
	/// Card file box.
	/// </summary>
	public const string CardFileBox = "🗃️";

	/// <summary>
	/// Card index dividers.
	/// </summary>
	public const string CardIndexDividers = "🗂️";

	/// <summary>
	/// Clipboard.
	/// </summary>
	public const string Clipboard = "📋";

	/// <summary>
	/// Dark shade.
	/// </summary>
	public const string DarkShade = "▓";

	/// <summary>
	/// File folder.
	/// </summary>
	public const string FileFolder = "📁";

	/// <summary>
	/// Framed picture.
	/// </summary>
	public const string FramedPicture = "🖼️";

	/// <summary>
	/// Globe showing Americas.
	/// </summary>
	public const string GlobeShowingAmericas = "🌎";

	/// <summary>
	/// Horizontal ellipsis.
	/// </summary>
	public const string HorizontalEllipsis = "…";

	/// <summary>
	/// Input latin letters.
	/// </summary>
	public const string InputLatinLetters = "🔤";

	/// <summary>
	/// <c>Aa</c> — a capital and a small letter, the conventional symbol of matching the case.
	/// </summary>
	public const string LetterCase = "Aa";

	/// <summary>
	/// Link.
	/// </summary>
	public const string Link = "🔗";

	/// <summary>
	/// Memo.
	/// </summary>
	public const string Memo = "📝";

	/// <summary>
	/// Middle dot.
	/// </summary>
	public const string MiddleDot = "·";

	/// <summary>
	/// Page facing up.
	/// </summary>
	public const string PageFacingUp = "📄";

	/// <summary>
	/// <c>...</c> — three full stops, the ellipsis of plain text.
	/// </summary>
	public const string ThreeDots = "...";

	/// <summary>
	/// <c>|ab|</c> — letters between two bars, the conventional symbol of matching a whole word.
	/// </summary>
	public const string WholeWord = "|ab|";
	#endregion
}
