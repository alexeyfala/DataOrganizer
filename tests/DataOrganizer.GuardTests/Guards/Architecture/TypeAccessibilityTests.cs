using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
	/// Name of the interface of the factory that the tools of Entity Framework find and call; the compilation lacks its
	/// library, so only the name tells it.
	/// </summary>
	private const string DesignTimeFactoryName = "IDesignTimeDbContextFactory";

	/// <summary>
	/// Item of a project file that opens the internals of its assembly to another assembly.
	/// </summary>
	private const string InternalsVisibleToName = "InternalsVisibleTo";

	/// <summary>
	/// Dynamic assembly where the mocking libraries of the tests build their doubles.
	/// </summary>
	private const string MockAssemblyName = "DynamicProxyGenAssembly2";

	/// <summary>
	/// Property of a project file that tells the kind of its output.
	/// </summary>
	private const string OutputTypeName = "OutputType";

	/// <summary>
	/// Start of the path of a file of the application.
	/// </summary>
	private const string SourcePrefix = $"{RepositoryFiles.SourceFolder}/";

	/// <summary>
	/// Start of the path of a file of the tests.
	/// </summary>
	private const string TestsPrefix = $"{RepositoryFiles.TestsFolder}/";

	/// <summary>
	/// Kinds of output of a program, whose public types CA1515 checks.
	/// </summary>
	private static readonly string[] ProgramOutputTypes = ["Exe", "WinExe"];
	#endregion

	#region Methods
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
				.Where(static x => x.FilePath.StartsWith(TestsPrefix, StringComparison.Ordinal))
				.Select(GetName)
		];

		HashSet<string> allowed = [MockAssemblyName, .. testProjects];

		// Act
		string[] violations =
		[
			.. projects
				.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal))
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

		TextFile[] projects =
		[
			.. RepositoryFiles
				.EnumerateRepositoryFiles("*.csproj")
				.Where(static x => x.FilePath.StartsWith(SourcePrefix, StringComparison.Ordinal))
		];

		Dictionary<INamedTypeSymbol, string> owners = new(
			projects.SelectMany(project => DeclaredTypeReader
				.FindTypes(compilation, GetFolder(project))
				.Where(static x => x is { ContainingType: null, DeclaredAccessibility: Accessibility.Public })
				.Select(type => KeyValuePair.Create(type, GetName(project)))),
			SymbolEqualityComparer.Default);

		HashSet<string> programs = [.. projects.Where(IsProgram).Select(GetName)];

		// Act
		HashSet<INamedTypeSymbol> needed =
		[
			with(SymbolEqualityComparer.Default),
			.. owners.Keys.Where(x => programs.Contains(owners[x]) || IsCalledOutsideCode(x)),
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
		TextFile[] projects,
		Dictionary<INamedTypeSymbol, string> owners)
	{
		return projects.SelectMany(project => TypeReferenceReader
			.FindTypes(compilation, GetFolder(project))
			.Where(x => owners.TryGetValue(x, out string? owner) && owner != GetName(project)));
	}

	/// <summary>
	/// Enumerates the types that the compiled code of another loaded assembly of the application names, its compiled
	/// markup included.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateNamedInCompiledCode(Dictionary<INamedTypeSymbol, string> owners)
	{
		Dictionary<ReferencedType, INamedTypeSymbol> types = owners
			.Keys
			.ToDictionary(x => IlTypeReferenceReader.CreateReference(owners[x], x));

		return AppAssemblies
			.Enumerate()
			.SelectMany(ReadReferences)
			.Where(types.ContainsKey)
			.Select(x => types[x]);
	}

	/// <summary>
	/// Enumerates the types of other projects whose static members the markup of the application project reads, matched
	/// by name: the compiler of the markup copies a constant by value, so the compiled markup names no type for it.
	/// </summary>
	private static IEnumerable<INamedTypeSymbol> EnumerateReadInMarkup(Dictionary<INamedTypeSymbol, string> owners)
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
			.Where(x => owners[x] != RepositoryFiles.ProjectFolder && ownerNames.Contains(x.Name));
	}

	/// <summary>
	/// Gets the folder of a project file as the start of the paths of the files of its project.
	/// </summary>
	private static string GetFolder(TextFile project)
	{
		return project.FilePath[..(project.FilePath.LastIndexOf('/', StringComparison.Ordinal) + 1)];
	}

	/// <summary>
	/// Gets the name of a project, which is the name of its assembly.
	/// </summary>
	private static string GetName(TextFile project) => Path.GetFileNameWithoutExtension(project.FilePath);

	/// <summary>
	/// Tells whether a program outside the code finds and calls a type: the installer its custom actions, the tools of
	/// Entity Framework a factory of a database context.
	/// </summary>
	private static bool IsCalledOutsideCode(INamedTypeSymbol type)
	{
		return type
			.GetMembers()
			.OfType<IMethodSymbol>()
			.Any(InstallerCustomActions.IsCustomAction)
			|| type.Interfaces.Any(static x => x.Name == DesignTimeFactoryName);
	}

	/// <summary>
	/// Tells whether a project builds a program.
	/// </summary>
	private static bool IsProgram(TextFile project)
	{
		return XDocument
			.Parse(project.Text)
			.Descendants(OutputTypeName)
			.Any(static x => ProgramOutputTypes.Contains(x.Value));
	}

	/// <summary>
	/// Reads the types of other assemblies that the file of a loaded assembly names.
	/// </summary>
	private static ReferencedType[] ReadReferences(Assembly assembly)
	{
		using FileStream image = File.OpenRead(assembly.Location);

		return [.. IlTypeReferenceReader.ReadTypes(image)];
	}
	#endregion
}
