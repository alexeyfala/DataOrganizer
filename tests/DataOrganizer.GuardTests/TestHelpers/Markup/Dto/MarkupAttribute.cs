namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// An attribute of an element of a markup source, with its place in the text.
/// </summary>
internal sealed record MarkupAttribute
{
	#region Properties
	/// <summary>
	/// Index in the text right after the closing quote.
	/// </summary>
	public required int End { get; init; }

	/// <summary>
	/// Line of the name, counted from 1.
	/// </summary>
	public required int Line { get; init; }

	/// <summary>
	/// Name with its prefix.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Index of the name in the text.
	/// </summary>
	public required int Offset { get; init; }

	/// <summary>
	/// Value with its references to characters resolved.
	/// </summary>
	public required string Value { get; init; }

	/// <summary>
	/// Index in the text right after the opening quote.
	/// </summary>
	public required int ValueOffset { get; init; }
	#endregion
}
