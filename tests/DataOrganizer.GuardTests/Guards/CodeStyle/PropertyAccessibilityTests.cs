using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the properties of the application against an access wider than their readers and writers need; the reads of
/// the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class PropertyAccessibilityTests
{
	#region Data
	/// <summary>
	/// Attribute of the property that the markup fills with the children of an element without naming it.
	/// </summary>
	private const string ContentAttributeName = "Avalonia.Metadata.ContentAttribute";

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";
	#endregion

	#region Methods
	/// <summary>
	/// A property of the application that only the code of its own type reads, and that nothing outside its type writes
	/// (the code of the application or of the tests, the markup), is private: an auto-property becomes a field.
	/// </summary>
	[Test]
	public void Properties_Read_Only_By_Their_Type_Are_Private()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IPropertySymbol[] properties = [.. EnumerateProperties(compilation)];

		HashSet<string> markupNames = [.. EnumerateMarkupNames()];

		// Act
		ILookup<string, PropertyRead> reads = PropertyReadReader
			.FindReads(compilation, [.. properties.Select(static x => x.Name).Distinct()], SourcePrefix)
			.ToLookup(static x => x.Name);

		IPropertySymbol[] readInside = [.. properties.Where(x => !markupNames.Contains(x.Name) && IsReadOnlyInside(x, reads[x.Name]))];

		// Only the properties read inside their type need their writes, which the whole compilation holds.
		ILookup<string, PropertyWrite> writes = PropertyWriteReader
			.FindWrites(compilation, [.. readInside.Select(static x => x.Name).Distinct()])
			.ToLookup(static x => x.Name);

		string[] wide =
		[
			.. readInside
				.Where(x => !IsWrittenOutside(x, writes[x.Name]))
				.Select(Describe)
		];

		// Assert
		properties
			.Should()
			.NotBeEmpty();

		wide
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
	/// Enumerates the names of the properties the markup of the application reads, may write through a binding or sets.
	/// </summary>
	private static IEnumerable<string> EnumerateMarkupNames()
	{
		return RepositoryFiles
			.EnumerateProjectMarkup()
			.SelectMany(static x => MarkupReadReader
				.EnumerateNames(x.Document)
				.Concat(MarkupWriteReader.EnumerateBoundNames(x.Document))
				.Concat(MarkupWriteReader.EnumerateSetNames(x.Document)));
	}

	/// <summary>
	/// Enumerates the properties of the application that are not private and serve only their own type: no indexer, no
	/// positional property of a record, no wrapper of a property of Avalonia, no content property of the markup, no
	/// member of an interface or its implementation, no virtual, abstract or overriding property.
	/// </summary>
	private static IEnumerable<IPropertySymbol> EnumerateProperties(Compilation compilation)
	{
		HashSet<IPropertySymbol> wrappers = new(
			AvaloniaPropertyReader
				.FindProperties(compilation, SourcePrefix)
				.Select(static x => x.Wrapper)
				.OfType<IPropertySymbol>(),
			SymbolEqualityComparer.Default);

		return DeclaredTypeReader
			.FindTypes(compilation, SourcePrefix)
			.Where(static x => x.TypeKind != TypeKind.Interface)
			.SelectMany(static x => x.GetMembers().OfType<IPropertySymbol>())
			.Where(x => x is { IsImplicitlyDeclared: false, IsIndexer: false, IsVirtual: false, IsAbstract: false, IsOverride: false }
				&& x.DeclaredAccessibility != Accessibility.Private
				&& !wrappers.Contains(x)
				&& !IsPositional(x)
				&& !IsMarkupContent(x)
				&& !ImplementsInterfaceMember(x));
	}

	/// <summary>
	/// Tells whether a property implements a member of an interface, which the code may read through the interface.
	/// </summary>
	private static bool ImplementsInterfaceMember(IPropertySymbol property)
	{
		return property
			.ContainingType
			.AllInterfaces
			.SelectMany(x => x.GetMembers(property.Name).OfType<IPropertySymbol>())
			.Any(x => SymbolEqualityComparer.Default.Equals(property.ContainingType.FindImplementationForInterfaceMember(x), property));
	}

	/// <summary>
	/// Tells whether the code of a type lies inside the type of a property: the type itself or a type nested in it; code
	/// outside any type lies outside it.
	/// </summary>
	private static bool IsInside(INamedTypeSymbol? type, IPropertySymbol property)
	{
		for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
		{
			if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, property.ContainingType.OriginalDefinition))
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Tells whether a property is the content property of its type, which the markup fills without naming it.
	/// </summary>
	private static bool IsMarkupContent(IPropertySymbol property)
	{
		return property
			.GetAttributes()
			.Any(static x => x.AttributeClass?.ToDisplayString() == ContentAttributeName);
	}

	/// <summary>
	/// Tells whether a property is a positional property of a record, declared by a parameter.
	/// </summary>
	private static bool IsPositional(IPropertySymbol property)
	{
		return property.DeclaringSyntaxReferences.Any(static x => x.GetSyntax() is ParameterSyntax);
	}

	/// <summary>
	/// Tells whether the code of the application reads a property, and only inside its type.
	/// </summary>
	private static bool IsReadOnlyInside(IPropertySymbol property, IEnumerable<PropertyRead> reads)
	{
		PropertyRead[] own = [.. reads.Where(x => PropertyReadReader.Reads(x, property))];

		return own.Length > 0 && own.All(x => IsInside(x.Reader, property));
	}

	/// <summary>
	/// Tells whether code outside the type of a property writes it, at the creation of its object or after it.
	/// </summary>
	private static bool IsWrittenOutside(IPropertySymbol property, IEnumerable<PropertyWrite> writes)
	{
		return writes.Any(x => PropertyWriteReader.Writes(x, property) && !IsInside(x.Writer, property));
	}
	#endregion
}
