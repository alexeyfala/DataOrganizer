using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A read of a property in the code: what it reads and where.
/// </summary>
internal sealed record PropertyRead
{
	#region Properties
	/// <summary>
	/// Path of the file that holds the read, as its syntax tree gives it.
	/// </summary>
	public required string FilePath { get; init; }

	/// <summary>
	/// Name of the property read.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// The property read, as declared; <see langword="null" /> when the compilation cannot tell it, and only the name is
	/// known.
	/// </summary>
	public required IPropertySymbol? Property { get; init; }

	/// <summary>
	/// The innermost type whose code reads; <see langword="null" /> for code outside a type.
	/// </summary>
	public required INamedTypeSymbol? Reader { get; init; }

	/// <summary>
	/// Place of the read in its file: the name read, or the value that a deconstruction reads.
	/// </summary>
	public required TextSpan Span { get; init; }
	#endregion
}
