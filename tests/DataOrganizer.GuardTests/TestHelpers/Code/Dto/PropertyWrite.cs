using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A write of a property in the code: what it writes, when and where.
/// </summary>
internal sealed record PropertyWrite
{
	#region Properties
	/// <summary>
	/// Path of the file that holds the write, as its syntax tree gives it.
	/// </summary>
	public required string FilePath { get; init; }

	/// <summary>
	/// <see langword="true" /> for a write at the creation of the object: by an object initializer, a <c>with</c>
	/// expression, or a constructor or an <c>init</c> accessor of the object itself.
	/// </summary>
	public required bool IsAtCreation { get; init; }

	/// <summary>
	/// Name of the property written.
	/// </summary>
	public required string Name { get; init; }

	/// <summary>
	/// The property written, as declared; <see langword="null" /> when the compilation cannot tell it, and only the name
	/// is known.
	/// </summary>
	public required IPropertySymbol? Property { get; init; }

	/// <summary>
	/// Place of the written name in its file.
	/// </summary>
	public required TextSpan Span { get; init; }

	/// <summary>
	/// The innermost type whose code writes; <see langword="null" /> for code outside a type.
	/// </summary>
	public required INamedTypeSymbol? Writer { get; init; }
	#endregion
}
