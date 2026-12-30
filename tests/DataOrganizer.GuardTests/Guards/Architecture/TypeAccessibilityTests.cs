using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Architecture;

/// <summary>
/// Guards the types of the libraries of the application against a visibility that no other project of the application
/// needs, and their internals against every project but the tests.
/// </summary>
[Guard]
[TestFixture]
internal sealed class TypeAccessibilityTests
{
	#region Data
	/// <summary>
	/// Item of a project file that opens the internals of its assembly to another assembly.
	/// </summary>
	private const string InternalsVisibleToName = "InternalsVisibleTo";

	/// <summary>
	/// Dynamic assembly where the mocking libraries of the tests build their doubles.
	/// </summary>
	private const string MockAssemblyName = "DynamicProxyGenAssembly2";
	#endregion

	#region Methods
	/// <summary>
	/// A class that the code registers behind an interface is internal: the other projects take the service through the
	/// interface, and whatever else they need of the class belongs to a type of its own.
	/// </summary>
	[Test]
	public void Classes_Registered_Behind_Interfaces_Are_Internal()
	{
		// Arrange
		INamedTypeSymbol[] classes =
		[
			.. ServiceRegistrationReader
				.FindRegistrations(SourceCompilation.Get(), RepositoryFiles.SourcePrefix)
				.Where(static x => x.Service?.TypeKind == TypeKind.Interface)
				.SelectMany(static x => x.Classes)
				.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
		];

		// Act
		string[] visible =
		[
			.. classes
				.Where(static x => x.DeclaredAccessibility == Accessibility.Public)
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		classes
			.Should()
			.NotBeEmpty();

		visible
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A project of the application opens its internals only to the test projects and to the assembly where the mocking
	/// libraries build their doubles.
	/// </summary>
	[Test]
	public void Internals_Are_Visible_Only_To_The_Tests()
	{
		// Arrange
		TextFile[] projects = [.. RepositoryFiles.EnumerateRepositoryFiles("*.csproj")];

		string[] testProjects =
		[
			.. projects
				.Where(static x => x.FilePath.StartsWith(RepositoryFiles.TestsPrefix, StringComparison.Ordinal))
				.Select(static x => SolutionProjects.GetName(x.FilePath))
		];

		HashSet<string> allowed = [MockAssemblyName, .. testProjects];

		// Act
		string[] violations =
		[
			.. projects
				.Where(static x => x.FilePath.StartsWith(RepositoryFiles.SourcePrefix, StringComparison.Ordinal))
				.SelectMany(project => XDocument
					.Parse(project.Text)
					.Descendants(InternalsVisibleToName)
					.Select(static x => x.Attribute("Include")!.Value)
					.Where(x => !allowed.Contains(x))
					.Select(x => $"{project.FilePath} opens its internals to {x}"))
		];

		// Assert
		testProjects
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A public type of a library of the application is internal when no other project of the application needs it:
	/// none names it or a member of it in C# or in compiled code, the markup reads no static member of it, no visible part
	/// of a public type names it, and no program outside the code calls it; the tests do not count.
	/// </summary>
	[Test]
	public void Types_Used_Only_By_Their_Project_Are_Internal()
	{
		// Arrange
		CSharpCompilation compilation = SourceCompilation.Get();

		SourceProject[] projects = SourceProjectReader.ReadProjects();

		Dictionary<INamedTypeSymbol, SourceProject> owners = SourceProjectReader.FindPublicTypes(compilation, projects);

		// Act
		HashSet<INamedTypeSymbol> needed =
		[
			with(SymbolEqualityComparer.Default),
			.. owners.Keys.Where(x => owners[x].IsProgram || OutsideCallers.IsCalled(x)),
			.. EnumerateNamedInCode(compilation, projects, owners),
			.. EnumerateNamedInCompiledCode(owners),
			.. EnumerateReadInMarkup(owners)
		];

		Queue<INamedTypeSymbol> pending = new(needed);

		while (pending.TryDequeue(out INamedTypeSymbol? type))
		{
			foreach (INamedTypeSymbol exposed in ExposedTypeReader.FindTypes(type))
			{
				if (owners.ContainsKey(exposed) && needed.Add(exposed))
				{
					pending.Enqueue(exposed);
				}
			}
		}

		string[] wide =
		[
			.. owners
				.Keys
				.Where(x => !needed.Contains(x))
				.Select(static x => SymbolDescription.Describe(x))
		];

		// Assert
		owners
			.Should()
			.NotBeEmpty();

		wide
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the types that the C# of another project names or reaches through their members.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateNamedInCode(
		Compilation compilation,
		SourceProject[] projects,
		Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		return projects.SelectMany(project => TypeReferenceReader
			.FindTypes(compilation, project.Folder)
			.Where(x => owners.TryGetValue(x, out SourceProject? owner) && owner.Name != project.Name));
	}

	/// <summary>
	/// Enumerates the types that the compiled code of another loaded assembly of the application names, its compiled
	/// markup included.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateNamedInCompiledCode(Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		Dictionary<ReferencedType, INamedTypeSymbol> types = owners
			.Keys
			.ToDictionary(x => IlTypeReferenceReader.CreateReference(owners[x].Name, x));

		return AppAssemblies
			.ReadImages(IlTypeReferenceReader.ReadTypes)
			.Where(types.ContainsKey)
			.Select(x => types[x]);
	}

	/// <summary>
	/// Enumerates the types of other projects whose static members the markup of the application project reads, matched
	/// by name: the compiler of the markup copies a constant by value, so the compiled markup names no type for it.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateReadInMarkup(Dictionary<INamedTypeSymbol, SourceProject> owners)
	{
		HashSet<string> ownerNames =
		[
			.. RepositoryFiles
				.EnumerateProjectMarkup()
				.SelectMany(static x => MarkupStaticReader.EnumerateMembers(x.Document))
				.Select(static x => x.OwnerName)
		];

		return owners
			.Keys
			.Where(x => owners[x].Name != RepositoryFiles.ProjectFolder && ownerNames.Contains(x.Name));
	}
	#endregion
}
