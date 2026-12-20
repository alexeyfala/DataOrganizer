using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the properties of Avalonia that the application registers against having no reader in its code or its markup;
/// the reads of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnreadAvaloniaPropertyTests
{
	#region Data
	/// <summary>
	/// Method that registers a property of another type for the type of the field.
	/// </summary>
	private const string AddOwnerName = "AddOwner";

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";
	#endregion

	#region Methods
	/// <summary>
	/// A property of Avalonia that the application registers is read by the code of the application, through its field
	/// outside its own members, its wrapper or its getter, or by its name in the markup; a property of the framework that
	/// the application adds an owner to is not checked.
	/// </summary>
	[Test]
	public void Properties_Are_Read()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		AvaloniaPropertyDeclaration[] properties =
		[
			.. AvaloniaPropertyReader
				.FindProperties(compilation, SourcePrefix)
				.Where(x => !AddsOwnerToFrameworkProperty(compilation, x.Field))
		];

		HashSet<string> markupNames = [.. EnumerateMarkupNames()];

		// Act
		HashSet<AvaloniaPropertyDeclaration> referenced = [.. FindReferenced(compilation, properties)];

		ILookup<string, PropertyRead> reads = PropertyReadReader
			.FindReads(compilation, [.. properties.Select(static x => x.Wrapper?.Name).OfType<string>()], SourcePrefix)
			.ToLookup(static x => x.Name);

		string[] unread =
		[
			.. properties
				.Where(x => !markupNames.Contains(x.Name) && !referenced.Contains(x) && !ReadsWrapper(x, reads[x.Name]))
				.Select(Describe)
		];

		// Assert
		properties
			.Should()
			.NotBeEmpty();

		unread
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tells whether a field registers a property of the framework for its type through <c>AddOwner</c>; the framework
	/// reads such a property, as an inherited one.
	/// </summary>
	private static bool AddsOwnerToFrameworkProperty(Compilation compilation, IFieldSymbol field)
	{
		if (field.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not VariableDeclaratorSyntax
			{
				Initializer.Value: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: AddOwnerName } access }
			} declarator)
		{
			return false;
		}

		return compilation
			.GetSemanticModel(declarator.SyntaxTree)
			.GetSymbolInfo(access.Expression)
			.Symbol is IFieldSymbol owned
			&& owned.Locations.All(static x => x.IsInMetadata);
	}

	/// <summary>
	/// Describes a property by the file and the line of its field, its type and the name of its field.
	/// </summary>
	private static string Describe(AvaloniaPropertyDeclaration property)
	{
		FileLinePositionSpan span = property.Field.Locations[0].GetLineSpan();

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {property.Field.ContainingType.Name}.{property.Field.Name}";
	}

	/// <summary>
	/// Enumerates the names of the properties the markup of the application reads.
	/// </summary>
	private static IEnumerable<string> EnumerateMarkupNames()
	{
		return RepositoryFiles
			.EnumerateProjectMarkup()
			.SelectMany(static x => MarkupReadReader.EnumerateNames(x.Document));
	}

	/// <summary>
	/// Enumerates the members that stand for a property: its field, its wrapper and its accessors.
	/// </summary>
	private static IEnumerable<ISymbol> EnumerateOwnMembers(AvaloniaPropertyDeclaration property)
	{
		return new ISymbol?[] { property.Field, property.Wrapper, property.Getter, property.Setter }.OfType<ISymbol>();
	}

	/// <summary>
	/// Finds the properties whose field or getter the code of the application names outside their own members; a name the
	/// compilation cannot tell counts for every property of that field or getter name, and a <c>nameof</c> only names.
	/// </summary>
	private static IEnumerable<AvaloniaPropertyDeclaration> FindReferenced(
		Compilation compilation,
		IReadOnlyCollection<AvaloniaPropertyDeclaration> properties)
	{
		Dictionary<ISymbol, AvaloniaPropertyDeclaration> owners = [with(SymbolEqualityComparer.Default)];

		foreach (AvaloniaPropertyDeclaration property in properties)
		{
			owners[property.Field] = property;

			if (property.Getter is { } getter)
			{
				owners[getter] = property;
			}
		}

		ILookup<string, AvaloniaPropertyDeclaration> byName = owners.ToLookup(static x => x.Key.Name, static x => x.Value);

		foreach (SyntaxTree tree in compilation.SyntaxTrees.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal)))
		{
			SemanticModel? model = null;

			foreach (IdentifierNameSyntax name in tree
				.GetRoot()
				.DescendantNodes()
				.OfType<IdentifierNameSyntax>()
				.Where(x => byName.Contains(x.Identifier.ValueText) && !NameofSyntax.IsInside(x)))
			{
				model ??= compilation.GetSemanticModel(tree);

				SymbolInfo info = model.GetSymbolInfo(name);

				ISymbol[] symbols = info.Symbol is { } symbol ? [symbol] : [.. info.CandidateSymbols];

				IEnumerable<AvaloniaPropertyDeclaration> named = symbols.Length == 0
					? byName[name.Identifier.ValueText]
					: symbols
						.Select(x => owners.GetValueOrDefault(x.OriginalDefinition))
						.OfType<AvaloniaPropertyDeclaration>();

				foreach (AvaloniaPropertyDeclaration property in named.Where(x => !IsInside(x, tree.FilePath, name.Span)))
				{
					yield return property;
				}
			}
		}
	}

	/// <summary>
	/// Tells whether a place of a file lies inside one of the members that stand for a property, as its registration.
	/// </summary>
	private static bool IsInside(AvaloniaPropertyDeclaration property, string filePath, TextSpan span)
	{
		return EnumerateOwnMembers(property)
			.SelectMany(static x => x.DeclaringSyntaxReferences)
			.Any(x => x.SyntaxTree.FilePath == filePath && x.Span.Contains(span));
	}

	/// <summary>
	/// Tells whether the code reads the wrapper of a property outside the members that stand for the property, as the
	/// getter of a direct property in its registration.
	/// </summary>
	private static bool ReadsWrapper(AvaloniaPropertyDeclaration property, IEnumerable<PropertyRead> reads)
	{
		return property.Wrapper is { } wrapper
			&& reads.Any(x => PropertyReadReader.Reads(x, wrapper) && !IsInside(property, x.FilePath, x.Span));
	}
	#endregion
}
