using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads which parameters of a method its body uses.
/// </summary>
internal static class ParameterReadReader
{
	#region Methods
	/// <summary>
	/// Finds the parameters that the body of a method does not read; none for a method without a body. A write reads only
	/// a <c>ref</c> parameter, and an <c>out</c> one, which every body has to write, is never found.
	/// </summary>
	public static IEnumerable<IParameterSymbol> FindUnread(Compilation compilation, IMethodSymbol method)
	{
		if (FindBody(method) is not { } body)
		{
			return [];
		}

		DataFlowAnalysis flow = compilation
			.GetSemanticModel(body.SyntaxTree)
			.AnalyzeDataFlow(body);

		return method
			.Parameters
			.Where(x => x.RefKind != RefKind.Out
				&& !flow.ReadInside.Contains(x, SymbolEqualityComparer.Default)
				&& !(x.RefKind == RefKind.Ref && flow.WrittenInside.Contains(x, SymbolEqualityComparer.Default)));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Finds the block or the expression of the body of a method.
	/// </summary>
	private static SyntaxNode? FindBody(IMethodSymbol method)
	{
		return method
			.DeclaringSyntaxReferences
			.Select(static x => x.GetSyntax())
			.OfType<BaseMethodDeclarationSyntax>()
			.Select(static x => (SyntaxNode?)x.Body ?? x.ExpressionBody?.Expression)
			.FirstOrDefault();
	}
	#endregion
}
