using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the methods of the application against an access wider than their callers need; a method the tests name stays
/// open to them.
/// </summary>
[Guard]
[TestFixture]
internal sealed class MethodAccessibilityTests
{
	#region Methods
	/// <summary>
	/// A method of the application that its own type calls, and that nothing outside its type names (the code of the
	/// application or of the tests, the markup), is private.
	/// </summary>
	[Test]
	public void Methods_Called_Only_By_Their_Type_Are_Private()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		IMethodSymbol[] methods = [.. EnumerateMethods(compilation)];

		// Act
		ILookup<string, Type> callers = AppAssemblies
			.Enumerate()
			.SelectMany(IlCallReader.ReadCalls)
			.ToLookup(static x => DocumentationIdWriter.Write(x.Method), static x => x.Caller);

		// Only the methods that no other type calls in the compiled code need their references in the source, which show
		// the tests, the projects the guards do not load and nameof.
		IMethodSymbol[] uncalledOutside =
		[
			.. methods.Where(x => callers[x.GetDocumentationCommentId()!].All(caller => IsInside(caller, x.ContainingType)))
		];

		ILookup<string, NamedReference<IMethodSymbol>> references = NamedReferenceReader
			.FindReferences<IMethodSymbol>(compilation, [.. uncalledOutside.Select(static x => x.Name).Distinct()])
			.ToLookup(static x => x.Name);

		string[] wide =
		[
			.. uncalledOutside
				.Where(x => IsNamedOnlyInside(x, references[x.Name], callers.Contains(x.GetDocumentationCommentId()!)))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		methods
			.Should()
			.NotBeEmpty();

		wide
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the methods of the application that the guard checks, the ones that are not private: no accessor of an
	/// attached property, no custom action of the installer, no virtual or abstract method, no method that overrides or
	/// implements another member.
	/// </summary>
	private static IEnumerable<IMethodSymbol> EnumerateMethods(Compilation compilation)
	{
		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation, RepositoryFiles.SourcePrefix)];

		HashSet<IMethodSymbol> accessors =
		[
			with(SymbolEqualityComparer.Default),
			.. AvaloniaPropertyReader.FindAccessors(compilation, RepositoryFiles.SourcePrefix)
		];

		return types
			.Where(static x => x.TypeKind != TypeKind.Interface)
			.SelectMany(static x => x.GetMembers().OfType<IMethodSymbol>())
			.Where(x => x is { MethodKind: MethodKind.Ordinary, IsImplicitlyDeclared: false, IsVirtual: false, IsAbstract: false }
				&& x.DeclaredAccessibility != Accessibility.Private
				&& !accessors.Contains(x)
				&& !InstallerCustomActions.IsCustomAction(x)
				&& !ServesOtherMember(x, types));
	}

	/// <summary>
	/// Tells whether a type of the compiled code is the owner or a type nested in it.
	/// </summary>
	private static bool IsInside(Type type, INamedTypeSymbol owner)
	{
		string ownerId = owner.GetDocumentationCommentId()!;

		for (Type? current = type; current is not null; current = current.DeclaringType)
		{
			if (DocumentationIdWriter.WriteType(current) == ownerId)
			{
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// Tells whether the code names a method, and only inside its type; <paramref name="isCalled" /> tells that the
	/// compiled code of its type calls it.
	/// </summary>
	private static bool IsNamedOnlyInside(
		IMethodSymbol method,
		IEnumerable<NamedReference<IMethodSymbol>> references,
		bool isCalled)
	{
		NamedReference<IMethodSymbol>[] own = [.. references.Where(x => NamedReferenceReader.Refers(x, method))];

		return (isCalled || own.Length > 0) && own.All(x => EnclosingTypeReader.IsInside(x.Referrer, method.ContainingType));
	}

	/// <summary>
	/// Tells whether a call of another member runs a method: the method overrides or implements one.
	/// </summary>
	private static bool ServesOtherMember(IMethodSymbol method, INamedTypeSymbol[] types)
	{
		return CallTargetReader
			.FindTargets(method, types)
			.Any(x => !SymbolEqualityComparer.Default.Equals(x, method.OriginalDefinition));
	}
	#endregion
}
