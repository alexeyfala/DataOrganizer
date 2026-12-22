using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the members of the public types of the libraries of the application against a visibility that no other
/// project of the application needs.
/// </summary>
[Guard]
[TestFixture]
internal sealed class MemberAccessibilityTests
{
	#region Data
	/// <summary>
	/// Metadata name of the base class of exceptions.
	/// </summary>
	private const string ExceptionName = "System.Exception";
	#endregion

	#region Methods
	/// <summary>
	/// A public or protected member of a public type of a library is internal, or private protected if protected, when
	/// no other project of the application needs it; the tests do not count.
	/// </summary>
	[Test]
	public void Members_Used_Only_By_Their_Project_Are_Internal()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		SourceProject[] projects = SourceProjectReader.ReadProjects();

		Dictionary<INamedTypeSymbol, SourceProject> owners = SourceProjectReader.FindPublicTypes(compilation, projects);

		HashSet<INamedTypeSymbol> contracts =
		[
			with(SymbolEqualityComparer.Default),
			.. DataContractReader.FindTypes(compilation, RepositoryFiles.SourcePrefix)
		];

		HashSet<INamedTypeSymbol> services =
		[
			with(SymbolEqualityComparer.Default),
			.. ServiceRegistrationReader
				.FindRegistrations(compilation, RepositoryFiles.SourcePrefix)
				.SelectMany(static x => x.Classes)
		];

		// The core library declares the base class of exceptions, and a search of it alone skips the other references.
		INamedTypeSymbol exception = compilation.ObjectType.ContainingAssembly.GetTypeByMetadataName(ExceptionName)!;

		ISymbol[] members =
		[
			.. owners
				.Keys
				.Where(static x => x.TypeKind is TypeKind.Class or TypeKind.Struct)
				.SelectMany(static x => x.GetMembers())
				.Where(x => IsChecked(
					x,
					contracts,
					services,
					exception))
		];

		// Act
		HashSet<ISymbol> needed =
		[
			with(SymbolEqualityComparer.Default),
			.. EnumerateNamedInCode(
				compilation,
				projects,
				owners),
			.. EnumerateNamedInCompiledCode(members, owners),
			.. EnumerateNamedInMarkup(members, owners)
		];

		string[] wide =
		[
			.. members
				.Where(x => !needed.Contains(x))
				.Select(static x => SymbolDescription.Describe(x, $"{x.Name} can be {GetNeededAccess(x)}"))
		];

		// Assert
		members
			.Should()
			.NotBeEmpty();

		wide
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the members of public types that the C# of another project names or reaches.
	/// </summary>
	private static IEnumerable<ISymbol> EnumerateNamedInCode(
		Compilation compilation,
		SourceProject[] projects,
		Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		return projects.SelectMany(project => MemberReferenceReader
			.FindMembers(compilation, project.Folder)
			.Where(x => owners.TryGetValue(x.ContainingType, out SourceProject? owner) && owner.Name != project.Name));
	}

	/// <summary>
	/// Enumerates the members that the compiled code of another loaded assembly of the application names, its compiled
	/// markup included.
	/// </summary>
	private static IEnumerable<ISymbol> EnumerateNamedInCompiledCode(ISymbol[] members, Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		HashSet<ReferencedMember> named = [.. AppAssemblies.ReadImages(IlMemberReferenceReader.ReadMembers)];

		return members.Where(x => IlMemberReferenceReader
			.CreateReferences(owners[x.ContainingType].Name, x)
			.Any(named.Contains));
	}

	/// <summary>
	/// Enumerates the members of other projects that the markup of the application project names, matched by name.
	/// </summary>
	private static IEnumerable<ISymbol> EnumerateNamedInMarkup(ISymbol[] members, Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		HashSet<string> names =
		[
			.. RepositoryFiles
				.EnumerateProjectMarkup()
				.SelectMany(static x => MarkupReadReader.EnumerateNames(x.Document))
		];

		return members.Where(x => owners[x.ContainingType].Name != RepositoryFiles.ProjectFolder && names.Contains(x.Name));
	}

	/// <summary>
	/// Gets the access a member needs when only its own project uses it.
	/// </summary>
	private static string GetNeededAccess(ISymbol member)
	{
		return member.DeclaredAccessibility == Accessibility.Protected
			? "private protected"
			: "internal";
	}

	/// <summary>
	/// Tells whether the guard checks a member: written in the code, public or protected, and with no access that C#, a
	/// library or a rule outside the code fixes.
	/// </summary>
	private static bool IsChecked(
		ISymbol member,
		HashSet<INamedTypeSymbol> contracts,
		HashSet<INamedTypeSymbol> services,
		INamedTypeSymbol exception)
	{
		// A required member cannot be less visible than its type (CS9032).
		if (member.IsImplicitlyDeclared
			|| member.IsOverride
			|| member.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal)
			|| member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }
			|| InterfaceMembers.IsImplementation(member)
			|| PrimaryConstructorMembers.IsDeclaredByParameters(member))
		{
			return false;
		}

		INamedTypeSymbol type = member.ContainingType;

		return member switch
		{
			IPropertySymbol => !contracts.Contains(type),
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => !(contracts.Contains(type) && !type.IsAbstract)
				&& !services.Contains(type)
				&& !IsStandardExceptionConstructor(constructor, exception),
			IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.Conversion } method => !InstallerCustomActions.IsCustomAction(method),
			IFieldSymbol or IEventSymbol => true,
			_ => false
		};
	}

	/// <summary>
	/// Tells whether a constructor of an exception is one of those CA1032 asks for.
	/// </summary>
	private static bool IsStandardExceptionConstructor(IMethodSymbol constructor, INamedTypeSymbol exception)
	{
		return TypeHierarchy.DerivesFrom(constructor.ContainingType, exception) && constructor.Parameters switch
		{
			[] => true,
			[{ Type.SpecialType: SpecialType.System_String }] => true,
			[{ Type.SpecialType: SpecialType.System_String }, { } inner] => SymbolEqualityComparer.Default.Equals(inner.Type, exception),
			_ => false
		};
	}
	#endregion
}
