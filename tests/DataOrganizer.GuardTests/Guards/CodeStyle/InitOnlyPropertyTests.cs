using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the properties of the application against a <c>set</c> that nothing uses after their object is created.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class InitOnlyPropertyTests
{
	#region Data
	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";

	/// <summary>
	/// Types of the bindings whose source is a property of the code; a template binding has a property of its control as
	/// its source.
	/// </summary>
	private static readonly string[] BindingNames = ["Binding", "CompiledBinding", "ReflectionBinding"];
	#endregion

	#region Methods
	/// <summary>
	/// An auto-property of the application with an open <c>set</c> takes <c>init</c> when neither the code nor a binding
	/// of the markup writes it after its object is created.
	/// </summary>
	[Test]
	public void Properties_Written_Only_At_Creation_Are_Init_Only()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IPropertySymbol[] properties = [.. EnumerateSettableProperties(compilation)];

		HashSet<string> boundNames = [.. EnumerateWritingBindingNames()];

		// Act
		ILookup<string, PropertyWrite> writes = PropertyWriteReader
			.FindWrites(compilation, [.. properties.Select(static x => x.Name)])
			.ToLookup(static x => x.Name);

		string[] initOnly =
		[
			.. properties
				.Where(x => !boundNames.Contains(x.Name) && !writes[x.Name].Any(write => PropertyWriteReader.Writes(write, x)))
				.Select(Describe)
		];

		// Assert
		properties
			.Should()
			.NotBeEmpty();

		initOnly
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a property by its file, its line, its type and its name.
	/// </summary>
	private static string Describe(IPropertySymbol property)
	{
		FileLinePositionSpan span = property.Locations[0].GetLineSpan();

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {property.ContainingType.Name}.{property.Name}";
	}

	/// <summary>
	/// Enumerates the auto-properties of the classes and the structs of the application whose <c>set</c> is open to other
	/// types: no static, overriding or partial property, none that implements the <c>set</c> of an interface.
	/// </summary>
	private static IEnumerable<IPropertySymbol> EnumerateSettableProperties(Compilation compilation)
	{
		foreach (SyntaxTree tree in compilation.SyntaxTrees.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal)))
		{
			SemanticModel model = compilation.GetSemanticModel(tree);

			foreach (PropertyDeclarationSyntax declaration in tree
				.GetRoot()
				.DescendantNodes()
				.OfType<PropertyDeclarationSyntax>()
				.Where(HasAutoSetter))
			{
				if (model.GetDeclaredSymbol(declaration) is { IsStatic: false, IsOverride: false, SetMethod.DeclaredAccessibility: not Accessibility.Private } property
					&& !ImplementsInterfaceSetter(property))
				{
					yield return property;
				}
			}
		}
	}

	/// <summary>
	/// Enumerates the names of the properties that a binding of the markup may write: the last name of the path of
	/// a binding whose mode is not one-way, a binding without a mode included, as the default mode of its target may
	/// write back.
	/// </summary>
	private static IEnumerable<string> EnumerateWritingBindingNames()
	{
		return RepositoryFiles
			.EnumerateProjectMarkup()
			.SelectMany(static x => MarkupBindingReader.Read(x.Document))
			.Where(static x => BindingNames.Contains(x.TypeName))
			.Select(static x => FindWrittenName(x.Path, x.Mode))
			.OfType<string>();
	}

	/// <summary>
	/// Finds the name of the property a binding may write: the last name of its path, or <see langword="null" /> when
	/// the binding is one-way or binds the source itself.
	/// </summary>
	private static string? FindWrittenName(string? path, string? mode)
	{
		if (path is null || mode is "OneTime" or "OneWay")
		{
			return null;
		}

		return IdentifierRegex()
			.Matches(path)
			.LastOrDefault()?
			.Value;
	}

	/// <summary>
	/// Tells whether a property of a class or a struct has a <c>set</c> without a body; a partial property has the body
	/// that a generator writes.
	/// </summary>
	private static bool HasAutoSetter(PropertyDeclarationSyntax declaration)
	{
		return declaration.Parent is ClassDeclarationSyntax or StructDeclarationSyntax
			&& !declaration.Modifiers.Any(SyntaxKind.PartialKeyword)
			&& declaration.AccessorList is { } accessors
			&& accessors.Accessors.Any(static x => x.IsKind(SyntaxKind.SetAccessorDeclaration) && x.Body is null && x.ExpressionBody is null);
	}

	/// <summary>
	/// Matches a name in the path of a binding.
	/// </summary>
	[GeneratedRegex(@"[A-Za-z_]\w*")]
	private static partial Regex IdentifierRegex();

	/// <summary>
	/// Tells whether a property implements the <c>set</c> of an interface, which the code writes through the interface.
	/// </summary>
	private static bool ImplementsInterfaceSetter(IPropertySymbol property)
	{
		return property
			.ContainingType
			.AllInterfaces
			.SelectMany(static x => x.GetMembers().OfType<IPropertySymbol>())
			.Any(x => x.SetMethod is { IsInitOnly: false }
				&& SymbolEqualityComparer.Default.Equals(property.ContainingType.FindImplementationForInterfaceMember(x), property));
	}
	#endregion
}
