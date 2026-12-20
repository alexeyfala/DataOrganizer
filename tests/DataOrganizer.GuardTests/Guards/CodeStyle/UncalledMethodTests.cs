using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the methods of the application against having no caller in its code; the calls of the tests do not count.
/// </summary>
[Guard]
[TestFixture]
internal sealed class UncalledMethodTests
{
	#region Data
	/// <summary>
	/// Name of the attribute of a custom action of the installer; the compilation lacks its library, so only the name
	/// tells it.
	/// </summary>
	private const string CustomActionName = "CustomAction";

	/// <summary>
	/// Name of the method the runtime starts a program with.
	/// </summary>
	private const string EntryPointName = "Main";

	/// <summary>
	/// Start of the path of a syntax tree of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";

	/// <summary>
	/// Attributes of an interface of COM, whose methods hold their places in its table, called or not.
	/// </summary>
	private static readonly string[] ComInterfaceNames =
	[
		"System.Runtime.InteropServices.ComImportAttribute",
		"System.Runtime.InteropServices.Marshalling.GeneratedComInterfaceAttribute"
	];
	#endregion

	#region Methods
	/// <summary>
	/// A method of the application that is not private has a caller in the application; a call through an interface or
	/// a base member counts for the implementations and the overrides.
	/// </summary>
	[Test]
	public void Methods_Are_Called()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, SourcePrefix)];

		IMethodSymbol[] methods = [.. EnumerateMethods(compilation, types)];

		Assembly[] assemblies = AppAssemblies.Enumerate();

		// Act
		MethodCall[] sourceCalls =
		[
			.. EnumerateUnloadedProjects(compilation, assemblies)
				.SelectMany(x => PassedArgumentReader.FindCalls(compilation, x))
		];

		HashSet<string> calledIds =
		[
			.. assemblies
				.SelectMany(IlCallReader.ReadCalledMethods)
				.Select(DocumentationIdWriter.Write),
			.. sourceCalls
				.Select(static x => x.Method?.GetDocumentationCommentId())
				.OfType<string>()
		];

		HashSet<string> calledNames =
		[
			.. sourceCalls
				.Where(static x => x.Method is null)
				.Select(static x => x.Name)
		];

		string[] uncalled =
		[
			.. methods
				.Where(x => !calledNames.Contains(x.Name) && !IsCalled(x, types, calledIds))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		methods
			.Should()
			.NotBeEmpty();

		uncalled
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the methods of the application that the guard checks.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateMethods(Compilation compilation, INamedTypeSymbol[] types)
	{
		AvaloniaPropertyDeclaration[] properties = [.. AvaloniaPropertyReader.FindProperties(compilation, SourcePrefix)];

		HashSet<IMethodSymbol> accessors =
		[
			with(SymbolEqualityComparer.Default),
			.. properties
				.Select(static x => x.Getter)
				.Concat(properties.Select(static x => x.Setter))
				.OfType<IMethodSymbol>()
		];

		return types
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(x => x is { MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion, IsImplicitlyDeclared: false }
				&& x.DeclaredAccessibility != Accessibility.Private
				&& !accessors.Contains(x)
				&& !IsCalledOutside(x, types));
	}

	/// <summary>
	/// Enumerates the path starts of the projects the guards do not load, whose calls only their source shows.
	/// </summary>
	private static IEnumerable<string> EnumerateUnloadedProjects(Compilation compilation, Assembly[] assemblies)
	{
		HashSet<string> loaded = [.. assemblies.Select(static x => x.GetName().Name!)];

		return compilation
			.SyntaxTrees
			.Select(static x => x.FilePath)
			.Where(static x => x.StartsWith(SourcePrefix, StringComparison.Ordinal))
			.Select(static x => x.Split('/')[1])
			.Distinct()
			.Where(x => !loaded.Contains(x))
			.Select(static x => $"{SourcePrefix}{x}/");
	}

	/// <summary>
	/// Tells whether the application calls a method or a member whose calls run it.
	/// </summary>
	private static bool IsCalled(
		IMethodSymbol method,
		INamedTypeSymbol[] types,
		HashSet<string> calledIds)
	{
		return CallTargetReader
			.FindTargets(method, types)
			.Any(x => calledIds.Contains(x.GetDocumentationCommentId()!));
	}

	/// <summary>
	/// Tells whether code outside the application calls or needs a method.
	/// </summary>
	private static bool IsCalledOutside(IMethodSymbol method, INamedTypeSymbol[] types)
	{
		return (method.IsStatic && method.Name == EntryPointName)
			|| method
				.GetAttributes()
				.Any(static x => x.AttributeClass?.Name.StartsWith(CustomActionName, StringComparison.Ordinal) == true)
			|| method
				.ContainingType
				.GetAttributes()
				.Any(static x => x.AttributeClass is { } type && ComInterfaceNames.Contains(type.ToDisplayString()))
			|| CallTargetReader.ServesLibrary(method, types);
	}
	#endregion
}
