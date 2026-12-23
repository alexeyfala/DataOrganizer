using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.TestHelpers.Code;

/// <summary>
/// Reads from a compilation the properties of Avalonia that its code registers, each with the members of its type that
/// stand for it by the naming of Avalonia.
/// </summary>
internal static class AvaloniaPropertyReader
{
	#region Data
	/// <summary>
	/// Base type of the fields that register the properties of Avalonia.
	/// </summary>
	private const string AvaloniaPropertyName = "Avalonia.AvaloniaProperty";

	/// <summary>
	/// Suffix of a field that registers a property, after the name of the property.
	/// </summary>
	private const string FieldSuffix = "Property";

	/// <summary>
	/// Prefix of the method that reads an attached property, before the name of the property.
	/// </summary>
	private const string GetterPrefix = "Get";

	/// <summary>
	/// Prefix of the method that writes an attached property, before the name of the property.
	/// </summary>
	private const string SetterPrefix = "Set";
	#endregion

	#region Methods
	/// <summary>
	/// Finds the static <c>Get</c> and <c>Set</c> methods of the attached properties that the files under the path
	/// register, every file by default.
	/// </summary>
	public static IEnumerable<IMethodSymbol> FindAccessors(Compilation compilation, string pathPrefix = "")
	{
		return FindProperties(compilation, pathPrefix)
			.SelectMany<AvaloniaPropertyDeclaration, IMethodSymbol?>(static x => [x.Getter, x.Setter])
			.OfType<IMethodSymbol>();
	}

	/// <summary>
	/// Finds the properties of Avalonia that the static fields of the files under the path register, every file by
	/// default.
	/// </summary>
	public static IEnumerable<AvaloniaPropertyDeclaration> FindProperties(Compilation compilation, string pathPrefix = "")
	{
		foreach (SyntaxTree tree in compilation.SyntaxTrees.Where(x => x.FilePath.StartsWith(pathPrefix, StringComparison.Ordinal)))
		{
			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (VariableDeclaratorSyntax declarator in tree
				.GetRoot()
				.DescendantNodes()
				.OfType<VariableDeclaratorSyntax>()
				.Where(static x => x.Parent?.Parent is FieldDeclarationSyntax))
			{
				if (model.GetDeclaredSymbol(declarator) is IFieldSymbol { IsStatic: true } field && DerivesFromAvaloniaProperty(field.Type))
				{
					yield return CreateDeclaration(field);
				}
			}
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the declaration of the property a field registers, with the wrapper and the accessors its type names after
	/// the property.
	/// </summary>
	private static AvaloniaPropertyDeclaration CreateDeclaration(IFieldSymbol field)
	{
		string name = field.Name.EndsWith(FieldSuffix, StringComparison.Ordinal) ? field.Name[..^FieldSuffix.Length] : field.Name;

		return new()
		{
			Field = field,
			Getter = FindAccessor(field.ContainingType, GetterPrefix + name, parameterCount: 1),
			Name = name,
			Setter = FindAccessor(field.ContainingType, SetterPrefix + name, parameterCount: 2),
			Wrapper = field
				.ContainingType
				.GetMembers(name)
				.OfType<IPropertySymbol>()
				.FirstOrDefault()
		};
	}

	/// <summary>
	/// Tells whether a type is a field type of the properties of Avalonia.
	/// </summary>
	private static bool DerivesFromAvaloniaProperty(ITypeSymbol type)
	{
		for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
		{
			if (current.ToDisplayString() == AvaloniaPropertyName)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Finds a static accessor of an attached property by its name and the number of its parameters.
	/// </summary>
	private static IMethodSymbol? FindAccessor(
		INamedTypeSymbol type,
		string name,
		int parameterCount)
	{
		return type
			.GetMembers(name)
			.OfType<IMethodSymbol>()
			.FirstOrDefault(x => x.IsStatic && x.Parameters.Length == parameterCount);
	}
	#endregion
}
