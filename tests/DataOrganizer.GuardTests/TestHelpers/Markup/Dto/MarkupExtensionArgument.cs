namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// An argument of a markup extension: positional or named, its value a literal or a nested markup extension.
/// </summary>
internal sealed record MarkupExtensionArgument
{
	#region Properties
	/// <summary>
	/// The nested markup extension the argument holds; <see langword="null" /> for a literal.
	/// </summary>
	public required MarkupExtension? Extension { get; init; }

	/// <summary>
	/// The literal the argument holds, quotes included; <see langword="null" /> for a nested markup extension.
	/// </summary>
	public required string? Literal { get; init; }

	/// <summary>
	/// Name of a named argument; <see langword="null" /> for a positional one.
	/// </summary>
	public required string? Name { get; init; }
	#endregion
}
