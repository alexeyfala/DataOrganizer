using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A place of the code that names a method: what it names and in which type.
/// </summary>
internal sealed record MethodReference
{
	#region Properties
	/// <summary>
	/// The method named, as declared; <see langword="null" /> when the compilation cannot tell it, and only the name is
	/// known.
	/// </summary>
	public required IMethodSymbol? Method { get; init; }

	/// <summary>
	/// Name of the method.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// The innermost type whose code names the method; <see langword="null" /> for code outside a type.
	/// </summary>
	public required INamedTypeSymbol? Referrer { get; init; }
	#endregion
}
