using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation where its code writes properties, at the creation of their object or after it.
/// </summary>
internal static class PropertyWriteReader
{
	#region Methods
	/// <summary>
	/// Finds the writes of the properties of the given names; a write whose property the compilation cannot tell comes
	/// with its name only.
	/// </summary>
	public static IEnumerable<PropertyWrite> FindWrites(Compilation compilation, IReadOnlyCollection<string> names)
	{
		HashSet<string> wanted = [.. names];

		foreach (SyntaxTree tree in compilation.SyntaxTrees)
		{
			SimpleNameSyntax[] targets =
			[
				.. tree
					.GetRoot()
					.DescendantNodes()
					.SelectMany(EnumerateTargets)
					.Where(x => wanted.Contains(x.Identifier.ValueText))
			];

			if (targets.Length == 0)
			{
				continue;
			}

			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (SimpleNameSyntax target in targets)
			{
				foreach (IPropertySymbol? property in MemberNameBinder.FindMembers<IPropertySymbol>(model, target))
				{
					yield return new()
					{
						FilePath = tree.FilePath,
						IsAtCreation = IsAtCreation(target),
						Name = target.Identifier.ValueText,
						Property = property,
						Span = target.Span,
						Writer = EnclosingTypeReader.Find(model, target)
					};
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a write counts for a property: a write of the property; a write with its name only counts for every
	/// property of that name.
	/// </summary>
	public static bool Writes(PropertyWrite write, IPropertySymbol property)
	{
		return write.Property is { } written
			? SymbolEqualityComparer.Default.Equals(written, property.OriginalDefinition)
			: write.Name == property.Name;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the names a node writes: the target of an assignment or of an increment, each name of
	/// a deconstruction.
	/// </summary>
	private static IEnumerable<SimpleNameSyntax> EnumerateTargets(SyntaxNode node)
	{
		return node switch
		{
			AssignmentExpressionSyntax assignment => WriteTargetReader.EnumerateWritten(assignment),
			PrefixUnaryExpressionSyntax unary when IsIncrement(unary) => WriteTargetReader.EnumerateNames(unary.Operand),
			PostfixUnaryExpressionSyntax unary when IsIncrement(unary) => WriteTargetReader.EnumerateNames(unary.Operand),
			_ => []
		};
	}

	/// <summary>
	/// Tells whether a written name is written at the creation of its object.
	/// </summary>
	private static bool IsAtCreation(SimpleNameSyntax name)
	{
		SyntaxNode? write = name
			.Ancestors()
			.FirstOrDefault(static x => x is AssignmentExpressionSyntax or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax);

		// An initializer names the members of the object it fills, which is new only in a creation or a with expression.
		if (write is AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax initializer })
		{
			return initializer.Parent is BaseObjectCreationExpressionSyntax or WithExpressionSyntax;
		}

		return IsOwnWriteAtCreation(name);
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
