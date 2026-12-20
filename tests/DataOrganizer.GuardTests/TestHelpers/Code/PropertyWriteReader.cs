using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation which properties its code writes after their object is created: outside an object
/// initializer, a <c>with</c> expression and the constructors and <c>init</c> accessors of the object itself.
/// </summary>
internal static class PropertyWriteReader
{
	#region Methods
	/// <summary>
	/// Finds the properties that the code writes after their object is created; a write whose property the compilation
	/// cannot tell counts for every property of its name.
	/// </summary>
	public static IEnumerable<IPropertySymbol> FindWritten(Compilation compilation, IReadOnlyCollection<IPropertySymbol> properties)
	{
		HashSet<string> names = [.. properties.Select(static x => x.Name)];

		HashSet<ISymbol> written = [with(SymbolEqualityComparer.Default)];

		HashSet<string> unresolvedNames = [];

		foreach (SyntaxTree tree in compilation.SyntaxTrees)
		{
			SimpleNameSyntax[] targets =
			[
				.. tree
					.GetRoot()
					.DescendantNodes()
					.SelectMany(EnumerateLaterTargets)
					.Where(x => names.Contains(x.Identifier.ValueText))
			];

			if (targets.Length == 0)
			{
				continue;
			}

			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (SimpleNameSyntax target in targets)
			{
				SymbolInfo info = model.GetSymbolInfo(target);

				if (info.Symbol is IPropertySymbol property)
				{
					written.Add(property.OriginalDefinition);
				}
				else if (info.Symbol is null)
				{
					IPropertySymbol[] candidates = [.. info.CandidateSymbols.OfType<IPropertySymbol>()];

					written.UnionWith(candidates.Select(static x => x.OriginalDefinition));

					if (candidates.Length == 0)
					{
						unresolvedNames.Add(target.Identifier.ValueText);
					}
				}
			}
		}

		return properties.Where(x => written.Contains(x.OriginalDefinition) || unresolvedNames.Contains(x.Name));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the names a node writes after the creation of their object: the target of an assignment or of an
	/// increment, each name of a deconstruction.
	/// </summary>
	private static IEnumerable<SimpleNameSyntax> EnumerateLaterTargets(SyntaxNode node)
	{
		IEnumerable<SimpleNameSyntax> names = node switch
		{
			AssignmentExpressionSyntax assignment => WriteTargetReader.EnumerateWritten(assignment),
			PrefixUnaryExpressionSyntax unary when IsIncrement(unary) => WriteTargetReader.EnumerateNames(unary.Operand),
			PostfixUnaryExpressionSyntax unary when IsIncrement(unary) => WriteTargetReader.EnumerateNames(unary.Operand),
			_ => []
		};

		// An initializer names the members of the object it fills, which is new only in a creation or a with expression.
		if (node is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax initializer })
		{
			return initializer.Parent is BaseObjectCreationExpressionSyntax or WithExpressionSyntax ? [] : names;
		}

		return names.Where(static x => !IsOwnWriteAtCreation(x));
	}

	/// <summary>
	/// Tells whether a node increments or decrements its operand.
	/// </summary>
	private static bool IsIncrement(ExpressionSyntax node)
	{
		return node.Kind() is SyntaxKind.PreIncrementExpression
			or SyntaxKind.PreDecrementExpression
			or SyntaxKind.PostIncrementExpression
			or SyntaxKind.PostDecrementExpression;
	}

	/// <summary>
	/// Tells whether a name writes a member of the object itself, bare or after <c>this</c> or <c>base</c>, in a
	/// constructor or an <c>init</c> accessor and not in a lambda or a local function inside them.
	/// </summary>
	private static bool IsOwnWriteAtCreation(SimpleNameSyntax name)
	{
		bool isOwn = name.Parent switch
		{
			MemberAccessExpressionSyntax access => access.Expression is ThisExpressionSyntax or BaseExpressionSyntax,
			MemberBindingExpressionSyntax => false,
			_ => true
		};

		SyntaxNode? owner = name
			.Ancestors()
			.FirstOrDefault(static x => x is BaseMethodDeclarationSyntax
				or AccessorDeclarationSyntax
				or AnonymousFunctionExpressionSyntax
				or LocalFunctionStatementSyntax);

		return isOwn
			&& (owner is ConstructorDeclarationSyntax || owner.IsKind(SyntaxKind.InitAccessorDeclaration));
	}
	#endregion
}
