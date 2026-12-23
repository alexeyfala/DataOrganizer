namespace DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

/// <summary>
/// A binding of the markup: its place, its type, its source, its mode and the property it sets.
/// </summary>
internal sealed record MarkupBinding
{
	#region Properties
	/// <summary>
	/// Whether the binding names its source by a member of its own, not in its path.
	/// </summary>
	public required bool HasSource { get; init; }

	/// <summary>
	/// Line of the binding, counted from 1; 0 when the document was read without its lines.
	/// </summary>
	public required int Line { get; init; }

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
	/// Type as the source writes it: <c>Binding</c>, <c>CompiledBinding</c>, <c>MultiBinding</c>,
	/// <c>ReflectionBinding</c> or <c>TemplateBinding</c>.
	/// </summary>
	public required string TypeName { get; init; }

	/// <summary>
	/// Whether the binding writes its source; one without a mode is one-way.
	/// </summary>
	public bool WritesSource => Mode is "TwoWay" or "OneWayToSource";
	#endregion
}
