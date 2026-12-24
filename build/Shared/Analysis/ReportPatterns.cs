using System.Text.RegularExpressions;

namespace DataOrganizer.Build;

/// <summary>
/// Patterns of the findings and of their messages.
/// </summary>
internal static partial class ReportPatterns
{
	#region Data
	/// <summary>
	/// Stand-in for a name in the template of a message.
	/// </summary>
	public const string HiddenName = "'...'";
	#endregion

	#region Methods
	/// <summary>
	/// A finding as MSBuild prints it: origin(place): subcategory level id: text (help link) [project::target
	/// framework]. The origin is a file or a tool, as CSC; the place, the subcategory, the id and the project may be
	/// missing.
	/// </summary>
	[GeneratedRegex(@"^\s*(?<origin>.+?)(?:\((?<line>\d+)(?:,(?<column>\d+))?(?:[-,]\d+)*\))? ?: (?:\S+ )?(?<level>info|warning|error) (?<id>\w*): (?<text>.+?)(?: \(https?://\S+\))?(?: \[(?<project>[^\[\]]+?)(?:::[^\]]*)?\])?$", RegexOptions.IgnoreCase)]
	public static partial Regex FindingLine();

	/// <summary>
	/// A name in a message: one in quotes, where the apostrophe inside a word, as in "user's", opens none; or a full
	/// name with dots that ends the message, as CA1707 writes a type name.
	/// </summary>
	[GeneratedRegex(@"(?<=^|[\s(])'[^']+'(?=[\s.,;:)]|$)|(?<=\s)(?:\w+\.)+\w+(?=\.?$)")]
	public static partial Regex MessageName();
	#endregion
}
