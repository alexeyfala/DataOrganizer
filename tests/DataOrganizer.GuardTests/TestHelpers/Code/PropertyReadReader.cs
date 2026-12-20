using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation where its code reads properties: every use of a property but the target of <c>=</c> and a
/// <c>nameof</c>, and a deconstruction of a record, which reads its positional properties.
/// </summary>
internal static class PropertyReadReader
{
	#region Data
	/// <summary>
	/// Name of the operator that only names a member.
	/// </summary>
	private const string NameofName = "nameof";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the reads of the properties of the given names in the files whose path starts with
	/// <paramref name="pathPrefix" />, every file by default; a read whose property the compilation cannot tell comes
	/// with its name only.
	/// </summary>
	public static IEnumerable<PropertyRead> FindReads(
		Compilation compilation,
		IReadOnlyCollection<string> names,
		string pathPrefix = "")
	{
		HashSet<string> wanted = [.. names];

		foreach (SyntaxTree tree in compilation
			.SyntaxTrees
			.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal)))
		{
			SyntaxNode root = tree.GetRoot();

			SimpleNameSyntax[] used =
			[
				.. root
					.DescendantNodes()
					.OfType<SimpleNameSyntax>()
					.Where(x => wanted.Contains(x.Identifier.ValueText))
			];

			AssignmentExpressionSyntax[] deconstructions =
			[
				.. root
					.DescendantNodes()
					.OfType<AssignmentExpressionSyntax>()
					.Where(IsDeconstruction)
			];

			ForEachVariableStatementSyntax[] loops =
			[
				.. root
					.DescendantNodes()
					.OfType<ForEachVariableStatementSyntax>()
			];

			if (used.Length == 0 && deconstructions.Length == 0 && loops.Length == 0)
			{
				continue;
			}

			SemanticModel model = compilation.GetSemanticModel(tree);

			HashSet<SimpleNameSyntax> assigned = [.. EnumerateAssignedNames(root)];

			foreach (SimpleNameSyntax name in used.Where(x => !assigned.Contains(x) && !IsInNameof(x)))
			{
				foreach (IPropertySymbol? property in PropertyNameBinder.FindProperties(model, name))
				{
					yield return CreateRead(model, name, name.Identifier.ValueText, property);
				}
			}

			foreach (AssignmentExpressionSyntax deconstruction in deconstructions)
			{
				foreach (PropertyRead read in CreateDeconstructionReads(
					model,
					model.GetDeconstructionInfo(deconstruction),
					deconstruction.Right,
					wanted))
				{
					yield return read;
				}
			}

			foreach (ForEachVariableStatementSyntax loop in loops)
			{
				foreach (PropertyRead read in CreateDeconstructionReads(
					model,
					model.GetDeconstructionInfo(loop),
					loop.Expression,
					wanted))
				{
					yield return read;
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a read counts for a property: a read of the property, of a member of its chain of overrides, or of
	/// a member of an interface it implements; a read with its name only counts for every property of that name.
	/// </summary>
	public static bool Reads(PropertyRead read, IPropertySymbol property)
	{
		if (read.Property is not { } target)
		{
			return read.Name == property.Name;
		}

		return target.Name == property.Name && (AreOneMember(target, property) || Implements(property, target));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether two properties are one member: the same, or one overrides the other.
	/// </summary>
	private static bool AreOneMember(IPropertySymbol first, IPropertySymbol second)
	{
		return EnumerateOverridden(first).Contains(second, SymbolEqualityComparer.Default)
			|| EnumerateOverridden(second).Contains(first, SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// Creates the reads of the positional properties of the given names that a deconstruction of a value reads through
	/// the <c>Deconstruct</c> a record generates; a hand-written one reads them in its own code.
	/// </summary>
	private static IEnumerable<PropertyRead> CreateDeconstructionReads(
		SemanticModel model,
		DeconstructionInfo info,
		ExpressionSyntax value,
		HashSet<string> names)
	{
		return EnumerateMethods(info)
			.Where(static x => x.IsImplicitlyDeclared)
			.SelectMany(static x => x.Parameters.Select(parameter => FindPositional(x.ContainingType, parameter.Name)))
			.OfType<IPropertySymbol>()
			.Where(x => names.Contains(x.Name))
			.Select(x => CreateRead(model, value, x.Name, x));
	}

	/// <summary>
	/// Creates a read of a property at a node, by the type around the node.
	/// </summary>
	private static PropertyRead CreateRead(SemanticModel model, SyntaxNode node, string name, IPropertySymbol? property)
	{
		return new()
		{
			FilePath = node.SyntaxTree.FilePath,
			Name = name,
			Property = property,
			Reader = node.FirstAncestorOrSelf<BaseTypeDeclarationSyntax>() is { } type
				? model.GetDeclaredSymbol(type)
				: null,
			Span = node.Span
		};
	}

	/// <summary>
	/// Enumerates the names that a plain assignment writes, its target or the members an initializer sets; a compound
	/// assignment also reads its target.
	/// </summary>
	private static IEnumerable<SimpleNameSyntax> EnumerateAssignedNames(SyntaxNode root)
	{
		return root
			.DescendantNodes()
			.OfType<AssignmentExpressionSyntax>()
			.Where(static x => x.IsKind(SyntaxKind.SimpleAssignmentExpression))
			.SelectMany(WriteTargetReader.EnumerateWritten);
	}

	/// <summary>
	/// Enumerates the <c>Deconstruct</c> methods of a deconstruction and of the ones nested in it.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateMethods(DeconstructionInfo info)
	{
		IEnumerable<IMethodSymbol> nested = info.Nested.SelectMany(EnumerateMethods);

		return info.Method is { } method ? [method, .. nested] : nested;
	}

	/// <summary>
	/// Enumerates a property and the properties it overrides, as declared.
	/// </summary>
	private static IEnumerable<IPropertySymbol> EnumerateOverridden(IPropertySymbol property)
	{
		for (IPropertySymbol? current = property; current is not null; current = current.OverriddenProperty)
		{
			yield return current.OriginalDefinition;
		}
	}

	/// <summary>
	/// Finds a positional property of a record by the name of its parameter, in the record or in a record it derives
	/// from.
	/// </summary>
	private static IPropertySymbol? FindPositional(INamedTypeSymbol record, string name)
	{
		for (INamedTypeSymbol? current = record; current is not null; current = current.BaseType)
		{
			if (current.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault() is { } property)
			{
				return property.OriginalDefinition;
			}
		}

		return null;
	}

	/// <summary>
	/// Tells whether a property, or a member of its chain of overrides, implements a member of an interface.
	/// </summary>
	private static bool Implements(IPropertySymbol property, IPropertySymbol member)
	{
		if (member.ContainingType.TypeKind != TypeKind.Interface)
		{
			return false;
		}

		return property
			.ContainingType
			.AllInterfaces
			.SelectMany(x => x.GetMembers(member.Name).OfType<IPropertySymbol>())
			.Where(x => SymbolEqualityComparer.Default.Equals(x.OriginalDefinition, member))
			.Select(property.ContainingType.FindImplementationForInterfaceMember)
			.OfType<IPropertySymbol>()
			.Any(x => AreOneMember(x.OriginalDefinition, property));
	}

	/// <summary>
	/// Tells whether an assignment deconstructs a value into variables or members.
	/// </summary>
	private static bool IsDeconstruction(AssignmentExpressionSyntax assignment)
	{
		return assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax;
	}

	/// <summary>
	/// Tells whether a name stands inside a <c>nameof</c>, which only names it.
	/// </summary>
	private static bool IsInNameof(SimpleNameSyntax name)
	{
		return name
			.Ancestors()
			.OfType<InvocationExpressionSyntax>()
			.Any(static x => x.Expression is IdentifierNameSyntax { Identifier.ValueText: NameofName });
	}
	#endregion
}
