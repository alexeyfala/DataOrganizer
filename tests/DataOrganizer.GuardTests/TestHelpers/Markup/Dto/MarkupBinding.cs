namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A binding of the markup: its type, its path, its mode and the property it sets.
/// </summary>
internal sealed record MarkupBinding
{
	#region Properties
	/// <summary>
	/// Mode as the source writes it; <see langword="null" /> when the binding gives none.
	/// </summary>
	public required string? Mode { get; init; }

	/// <summary>
	/// Path as the source writes it, quotes included; <see langword="null" /> when the binding gives none.
	/// </summary>
	public required string? Path { get; init; }

	/// <summary>
	/// Name of the property the binding sets, without its owner; <see langword="null" /> when the markup names none.
	/// </summary>
	public required string? Target { get; init; }

	/// <summary>
	/// Type as the source writes it: <c>Binding</c>, <c>CompiledBinding</c>, <c>ReflectionBinding</c> or
	/// <c>TemplateBinding</c>.
	/// </summary>
	public required string TypeName { get; init; }
	#endregion
}
