using Microsoft.CodeAnalysis;
using System.Collections.Generic;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A call of a method on a service collection, such as a registration of a service.
/// </summary>
internal sealed record ServiceRegistration
{
	#region Properties
	/// <summary>
	/// Classes declared in the compilation that the call names as the values it registers: its type arguments, the types
	/// of its arguments and of what its factories return.
	/// </summary>
	public required IReadOnlyList<INamedTypeSymbol> Classes { get; init; }

	/// <summary>
	/// Innermost type declared around the call; <see langword="null" /> for code outside a type.
	/// </summary>
	public required INamedTypeSymbol? Holder { get; init; }

	/// <summary>
	/// Place of the call in the code.
	/// </summary>
	public required Location Location { get; init; }
	#endregion
}
