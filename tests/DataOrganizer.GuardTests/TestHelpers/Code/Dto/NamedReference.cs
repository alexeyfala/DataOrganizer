using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DataOrganizer.GuardTests.TestHelpers.Code.Dto;

/// <summary>
/// A place of the code that names a member of one kind: what it names and in which type.
/// </summary>
/// <typeparam name="TSymbol">Kind of the member.</typeparam>
internal sealed record NamedReference<TSymbol> where TSymbol : class, ISymbol
{
	#region Properties
	/// <summary>
	/// The member named, as declared; <see langword="null" /> when the compilation cannot tell it, and only the name is
	/// known.
	/// </summary>
	public required TSymbol? Member { get; init; }

	/// <summary>
	/// Name of the member.
	/// </summary>
	public string Name => Syntax.Identifier.ValueText;

	/// <summary>
	/// The innermost type whose code names the member; <see langword="null" /> for code outside a type.
	/// </summary>
	public required INamedTypeSymbol? Referrer { get; init; }

	/// <summary>
	/// The name in the code.
	/// </summary>
	public required SimpleNameSyntax Syntax { get; init; }
	#endregion
}
