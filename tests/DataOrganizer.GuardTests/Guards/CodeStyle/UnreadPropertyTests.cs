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

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the properties and the generated commands of the application against having no reader in its code or its
/// markup; the reads of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UnreadPropertyTests
{
	#region Data
	/// <summary>
	/// Suffix of an asynchronous method that the name of its command leaves out.
	/// </summary>
	private const string AsyncSuffix = "Async";

	/// <summary>
	/// Base type of the fields that register the properties of Avalonia.
	/// </summary>
	private const string AvaloniaPropertyName = "Avalonia.AvaloniaProperty";

	/// <summary>
	/// Suffix that the name of a command adds to the name of its method.
	/// </summary>
	private const string CommandSuffix = "Command";

	/// <summary>
	/// Prefix of a handler that the name of its command leaves out.
	/// </summary>
	private const string HandlerPrefix = "On";

	/// <summary>
	/// Suffix of the field that registers a property of Avalonia, after the name of the property that wraps it.
	/// </summary>
	private const string PropertyFieldSuffix = "Property";

	/// <summary>
	/// Attribute of a method for which a generator writes a command property.
	/// </summary>
	private const string RelayCommandName = "CommunityToolkit.Mvvm.Input.RelayCommandAttribute";

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";
	#endregion

	#region Methods
	/// <summary>
	/// A command that <c>[RelayCommand]</c> generates for a method of the application is named by the markup or by
	/// the code of the application.
	/// </summary>
	[Test]
	public void Commands_Are_Read()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IMethodSymbol[] methods = [.. EnumerateCommandMethods(compilation)];

		HashSet<string> markupNames = [.. EnumerateMarkupNames()];

		// Act
		// Generators do not run in the compilation, so the code names a command without binding it.
		HashSet<string> codeNames =
		[
			.. PropertyReadReader
				.FindReads(compilation, [.. methods.Select(GetCommandName)], SourcePrefix)
				.Where(static x => x.Property is null)
				.Select(static x => x.Name)
		];

		string[] unread =
		[
			.. methods
				.Where(x => !markupNames.Contains(GetCommandName(x)) && !codeNames.Contains(GetCommandName(x)))
				.Select(static x => Describe(x, GetCommandName(x)))
		];

		// Assert
		methods
			.Should()
			.NotBeEmpty();

		unread
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A property of the application that is not private is read by the code or the markup of the application; a read
	/// through an interface or a base member counts for the implementations and the overrides.
	/// </summary>
	[Test]
	public void Properties_Are_Read()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IPropertySymbol[] properties = [.. EnumerateProperties(compilation)];

		HashSet<string> markupNames = [.. EnumerateMarkupNames()];

		// Act
		ILookup<string, PropertyRead> reads = PropertyReadReader
			.FindReads(compilation, [.. properties.Select(static x => x.Name).Distinct()], SourcePrefix)
			.ToLookup(static x => x.Name);

		string[] unread =
		[
			.. properties
				.Where(x => !markupNames.Contains(x.Name) && !reads[x.Name].Any(read => PropertyReadReader.Reads(read, x)))
				.Select(static x => Describe(x, x.Name))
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
	/// Describes a member by its file, its line, its type and the name it gives.
	/// </summary>
	private static string Describe(ISymbol member, string name)
	{
		FileLinePositionSpan span = member.Locations[0].GetLineSpan();

		return $"{span.Path}:{span.StartLinePosition.Line + 1} {member.ContainingType.Name}.{name}";
	}

	/// <summary>
	/// Enumerates the methods of the application marked with <c>[RelayCommand]</c>.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateCommandMethods(Compilation compilation)
	{
		return EnumerateTypes(compilation)
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(static x => x.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == RelayCommandName));
	}

	/// <summary>
	/// Enumerates the types that the tree of a semantic model declares, nested ones included.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateDeclaredTypes(SemanticModel model)
	{
		return model
			.SyntaxTree
			.GetRoot()
			.DescendantNodes()
			.OfType<BaseTypeDeclarationSyntax>()
			.Select(x => model.GetDeclaredSymbol(x))
			.OfType<INamedTypeSymbol>();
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
	/// Enumerates the properties of the application that are not private, positional ones of records included: no
	/// indexer, no wrapper of a property of Avalonia, no override or implementation of a member outside the solution.
	/// </summary>
	private static IEnumerable<IPropertySymbol> EnumerateProperties(Compilation compilation)
	{
		return EnumerateTypes(compilation)
			.SelectMany(static x => x.GetMembers().OfType<IPropertySymbol>())
			.Where(static x => x is { IsImplicitlyDeclared: false, IsIndexer: false }
				&& x.DeclaredAccessibility != Accessibility.Private
				&& !IsAvaloniaWrapper(x)
				&& !ServesOutside(x));
	}

	/// <summary>
	/// Enumerates the types declared in the application, a partial one once.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateTypes(Compilation compilation)
	{
		return compilation
			.SyntaxTrees
			.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal))
			.SelectMany(tree => EnumerateDeclaredTypes(compilation.GetSemanticModel(tree)))
			.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// Gets the name of the command that <c>[RelayCommand]</c> generates for a method: its name without the prefix of
	/// a handler and the suffix of an asynchronous method, with the suffix of a command.
	/// </summary>
	private static string GetCommandName(IMethodSymbol method)
	{
		string name = method.Name;

		if (name.Length > HandlerPrefix.Length && name.StartsWith(HandlerPrefix, StringComparison.Ordinal) && char.IsUpper(name[HandlerPrefix.Length]))
		{
			name = name[HandlerPrefix.Length..];
		}

		if (name.EndsWith(AsyncSuffix, StringComparison.Ordinal))
		{
			name = name[..^AsyncSuffix.Length];
		}

		return name + CommandSuffix;
	}

	/// <summary>
	/// Tells whether a property wraps a property of Avalonia: its type registers the property in a static field named
	/// after it.
	/// </summary>
	private static bool IsAvaloniaWrapper(IPropertySymbol property)
	{
		return property
			.ContainingType
			.GetMembers(property.Name + PropertyFieldSuffix)
			.OfType<IFieldSymbol>()
			.Any(static x => x.IsStatic && DerivesFromAvaloniaProperty(x.Type));
	}

	/// <summary>
	/// Tells whether a property overrides or implements a member outside the solution, which the framework reads.
	/// </summary>
	private static bool ServesOutside(IPropertySymbol property)
	{
		IPropertySymbol root = property;

		while (root.OverriddenProperty is { } overridden)
		{
			root = overridden;
		}

		if (root.Locations.All(static x => x.IsInMetadata))
		{
			return true;
		}

		return property
			.ContainingType
			.AllInterfaces
			.Where(static x => x.Locations.All(static location => location.IsInMetadata))
			.SelectMany(x => x.GetMembers(property.Name).OfType<IPropertySymbol>())
			.Any(x => SymbolEqualityComparer.Default.Equals(property.ContainingType.FindImplementationForInterfaceMember(x), property));
	}
	#endregion
}
