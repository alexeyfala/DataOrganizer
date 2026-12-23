using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Finds the members of one kind that a name in the code refers to.
/// </summary>
internal static class MemberNameBinder
{
	#region Methods
	/// <summary>
	/// Finds the members a name refers to, as declared: the one it binds to, or the candidates when the binding fails;
	/// one unknown member, <see langword="null" />, when the compilation has no candidate, and none when it refers to
	/// something else.
	/// </summary>
	public static IEnumerable<TSymbol?> FindMembers<TSymbol>(SemanticModel model, SimpleNameSyntax name) where TSymbol : class, ISymbol
	{
		SymbolInfo info = model.GetSymbolInfo(name);

		if (info.Symbol is not null)
		{
			return info.Symbol is TSymbol member ? [GetDeclaration(member)] : [];
		}

		if (info.CandidateSymbols.Length == 0)
		{
			return [null];
		}

		return info
			.CandidateSymbols
			.OfType<TSymbol>()
			.Select(GetDeclaration);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Gets the declaration of a member; an extension method called on its receiver gives the static method.
	/// </summary>
	private static TSymbol GetDeclaration<TSymbol>(TSymbol member) where TSymbol : class, ISymbol
	{
		ISymbol declared = member is IMethodSymbol { ReducedFrom: { } extension } ? extension : member;

		return (TSymbol)declared.OriginalDefinition;
	}
	#endregion
}
