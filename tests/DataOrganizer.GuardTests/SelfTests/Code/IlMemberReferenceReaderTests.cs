using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="IlMemberReferenceReader" /> type.
/// </summary>
[TestFixture]
internal sealed class IlMemberReferenceReaderTests
{
	#region Data
	/// <summary>
	/// Name of the assembly of the library that the samples name.
	/// </summary>
	private const string LibraryName = "Library";

	/// <summary>
	/// Code of the library that the samples name.
	/// </summary>
	private const string LibrarySource =
		"""
		namespace N
		{
			public class A
			{
				public const int Value = 1;

				public static int Field;

				public event System.Action? E;

				public int P { get; set; }

				public void G<T>() { }

				public void M() { }

				public class Nested
				{
					public static void M() { }
				}
			}

			public class B<T>
			{
				public void M() { }
			}
		}
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="IlMemberReferenceReader.CreateReferences" />: the references made for declared members are those the
	/// metadata of an assembly that names them holds: a constructor, both accessors of a property and of an event, a
	/// field, a method and a method of a generic type.
	/// </summary>
	[Test]
	public void CreateReferences_Match_The_References_The_Metadata_Holds()
	{
		// Arrange
		Compilation library = CompileLibrary();

		Compilation sample = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { void X(N.A a, N.B<int> b, System.Action h) { _ = new N.A(); a.P = a.P; a.E += h; a.E -= h; N.A.Field = 1; a.M(); b.M(); } }"),
			references: [MetadataReference.CreateFromImage(CompilationFactory.Emit(library))]);

		using MemoryStream image = new(CompilationFactory.Emit(sample));

		ReferencedMember[] read =
		[
			.. IlMemberReferenceReader
				.ReadMembers(image)
				.Where(static x => x.Type.AssemblyName == LibraryName)
		];

		INamedTypeSymbol a = library.GetTypeByMetadataName("N.A")!;

		ISymbol[] members =
		[
			a.InstanceConstructors[0],
			.. a.GetMembers("P"),
			.. a.GetMembers("E"),
			.. a.GetMembers("Field"),
			.. a.GetMembers("M"),
			.. library
				.GetTypeByMetadataName("N.B`1")!
				.GetMembers("M")
		];

		// Act
		ReferencedMember[] created = [.. members.SelectMany(static x => IlMemberReferenceReader.CreateReferences(LibraryName, x))];

		// Assert
		created
			.Should()
			.BeEquivalentTo(read);
	}

	/// <summary>
	/// <see cref="IlMemberReferenceReader.ReadMembers" />: each member of a type of another assembly that the code names
	/// is read, an accessor by its own name and a member of a generic type through its definition; a constant and a
	/// member of a nested type are not.
	/// </summary>
	[TestCaseSource(nameof(ReferenceSamples))]
	public void ReadMembers_Reads_The_Members_Of_Other_Assemblies(string source, params string[] expected)
	{
		// Arrange
		Compilation sample = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(source),
			references: [MetadataReference.CreateFromImage(CompilationFactory.Emit(CompileLibrary()))]);

		using MemoryStream image = new(CompilationFactory.Emit(sample));

		// Act
		string[] read =
		[
			.. IlMemberReferenceReader
				.ReadMembers(image)
				.Where(static x => x.Type.AssemblyName == LibraryName)
				.Select(static x => $"{x.Type.FullName}.{x.Name}")
		];

		// Assert
		read
			.Should()
			.Equal(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Compiles the library that the samples name.
	/// </summary>
	private static CSharpCompilation CompileLibrary()
	{
		return CompilationFactory
			.CreateCompilation(SourceMarkup.Parse(LibrarySource))
			.WithAssemblyName(LibraryName);
	}

	/// <summary>
	/// Samples of code that names the members of the library, each with the full names of the members read.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferenceSamples()
	{
		yield return new TestCaseData("class C { void X(N.A a) => a.M(); }", "N.A.M")
			.SetName("{m}(method)");

		yield return new TestCaseData("class C { object X() => new N.A(); }", "N.A..ctor")
			.SetName("{m}(constructor)");

		yield return new TestCaseData("class C { int X(N.A a) => a.P; }", "N.A.get_P")
			.SetName("{m}(property read)");

		yield return new TestCaseData("class C { void X(N.A a) => a.P = 1; }", "N.A.set_P")
			.SetName("{m}(property write)");

		yield return new TestCaseData("class C { void X(N.A a, System.Action h) => a.E += h; }", "N.A.add_E")
			.SetName("{m}(event)");

		yield return new TestCaseData("class C { int X() => N.A.Field; }", "N.A.Field")
			.SetName("{m}(static field)");

		yield return new TestCaseData("class C { void X(N.A a) => a.G<int>(); }", "N.A.G")
			.SetName("{m}(generic method)");

		yield return new TestCaseData("class C { void X(N.B<int> b) => b.M(); }", "N.B`1.M")
			.SetName("{m}(member of a generic type)");

		yield return new TestCaseData("class C { int X() => N.A.Value; }")
			.SetName("{m}(constant)");

		yield return new TestCaseData("class C { void X() => N.A.Nested.M(); }")
			.SetName("{m}(member of a nested type)");
	}
	#endregion
}
