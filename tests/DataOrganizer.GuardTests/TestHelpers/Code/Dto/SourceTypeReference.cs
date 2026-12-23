using Microsoft.CodeAnalysis;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A place of the code or of the markup that names a type or reaches it through a member.
/// </summary>
internal sealed record SourceTypeReference
{
	#region Properties
	/// <summary>
	/// Tells whether the place names the type as a base class or an interface of the type it declares.
	/// </summary>
	public required bool IsBase { get; init; }

	/// <summary>
	/// The innermost type whose code or markup names the type; <see langword="null" /> outside a type.
	/// </summary>
	public required INamedTypeSymbol? Referrer { get; init; }

	/// <summary>
	/// The type named, as declared.
	/// </summary>
	public required INamedTypeSymbol Type { get; init; }
	#endregion
}
