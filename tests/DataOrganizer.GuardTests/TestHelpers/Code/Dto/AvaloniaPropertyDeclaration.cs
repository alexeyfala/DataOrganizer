using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A property of Avalonia that the code registers: its field and the members of its type that stand for it.
/// </summary>
internal sealed record AvaloniaPropertyDeclaration
{
	#region Properties
	/// <summary>
	/// The static field that registers the property.
	/// </summary>
	public required IFieldSymbol Field { get; init; }

	/// <summary>
	/// The static <c>Get</c> method of an attached property; <see langword="null" /> when the type has none.
	/// </summary>
	public required IMethodSymbol? Getter { get; init; }

	/// <summary>
	/// Name of the property: the name of its field without the <c>Property</c> suffix.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// The static <c>Set</c> method of an attached property; <see langword="null" /> when the type has none.
	/// </summary>
	public required IMethodSymbol? Setter { get; init; }

	/// <summary>
	/// The property of the type that wraps it; <see langword="null" /> when the type has none.
	/// </summary>
	public required IPropertySymbol? Wrapper { get; init; }
	#endregion
}
