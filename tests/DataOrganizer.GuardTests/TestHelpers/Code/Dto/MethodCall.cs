using Microsoft.CodeAnalysis;
using System.Collections.Generic;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A call of a method in the code: what it calls and which parameters it gives a value.
/// </summary>
internal sealed record MethodCall
{
	#region Properties
	/// <summary>
	/// The method called, as declared; <see langword="null" /> when the compilation cannot tell it, and only the name is
	/// known.
	/// </summary>
	public required IMethodSymbol? Method { get; init; }

	/// <summary>
	/// Name of the method called.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// Ordinals of the parameters the call gives a value other than their default; <see langword="null" /> when the call
	/// may give a value to every parameter.
	/// </summary>
	public required IReadOnlyList<int>? Passed { get; init; }
	#endregion
}
