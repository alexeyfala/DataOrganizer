using System.Xml;

namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A node of a markup source as the XML reader meets it, with its place in the text.
/// </summary>
internal sealed record MarkupNode
{
	#region Properties
	/// <summary>
	/// Attributes of an element in the order of the source; empty for other nodes.
	/// </summary>
	public required MarkupAttribute[] Attributes { get; init; }

	/// <summary>
	/// Depth in the tree: 0 for the root element, one more for each element around the node.
	/// </summary>
	public required int Depth { get; init; }

	/// <summary>
	/// Index in the text right after the node: after the bracket of a tag, after the end of a comment.
	/// </summary>
	public required int End { get; init; }

	/// <summary>
	/// Whether an element closes itself with <c>/&gt;</c>.
	/// </summary>
	public required bool IsEmptyElement { get; init; }

	/// <summary>
	/// Kind of the node.
	/// </summary>
	public required XmlNodeType Kind { get; init; }

	/// <summary>
	/// Line of the start of the node, counted from 1.
	/// </summary>
	public required int Line { get; init; }

	/// <summary>
	/// Name of an element with its prefix; empty for other nodes.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Index of the start of the node in the text: the bracket of a tag or a comment, the first character of a text.
	/// </summary>
	public required int Offset { get; init; }

	/// <summary>
	/// Text of a comment, a text or a whitespace, its line ends written as <c>\n</c>; empty for a tag.
	/// </summary>
	public required string Value { get; init; }
	#endregion
}
