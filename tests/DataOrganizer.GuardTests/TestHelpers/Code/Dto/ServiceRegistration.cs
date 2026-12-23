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
	/// Tells whether the call registers the service under a key.
	/// </summary>
	public required bool IsKeyed { get; init; }

	/// <summary>
	/// The key; <see langword="null" /> without a key and for a key that is no constant.
	/// </summary>
	public required object? Key { get; init; }

	/// <summary>
	/// Library that declares the method called; <see langword="null" /> for a method of the code.
	/// </summary>
	public required IAssemblySymbol? Library { get; init; }

	/// <summary>
	/// Place of the call in the code.
	/// </summary>
	public required Location Location { get; init; }

	/// <summary>
	/// Type of the service registered; <see langword="null" /> when the call names none or a type parameter of the method
	/// around it.
	/// </summary>
	public required ITypeSymbol? Service { get; init; }
	#endregion
}
