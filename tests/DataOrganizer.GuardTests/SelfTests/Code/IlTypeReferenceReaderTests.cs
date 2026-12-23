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
/// Tests of <see cref="IlTypeReferenceReader" /> type.
/// </summary>
[TestFixture]
internal sealed class IlTypeReferenceReaderTests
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
				public class Nested { }

				public static void M() { }
			}

			public class G<T> { }

			public static class K
			{
				public const int Value = 1;

				public static int Field;
			}
		}

		public class Top { }
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="IlTypeReferenceReader.CreateReference" />: the reference made for a declared type is the one the
	/// metadata of an assembly that names it holds, for a generic type and a type of the global namespace too.
	/// </summary>
	[Test]
	public void CreateReference_Matches_The_Reference_The_Metadata_Holds()
	{
		// Arrange
		Compilation library = CompileLibrary();

		Compilation sample = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { N.A a = null!; N.G<int> g = null!; Top t = null!; }"),
			references: [MetadataReference.CreateFromImage(CompilationFactory.Emit(library))]);

		using MemoryStream image = new(CompilationFactory.Emit(sample));

		ReferencedType[] read =
		[
			.. IlTypeReferenceReader
				.ReadTypes(image)
				.Where(static x => x.AssemblyName == LibraryName)
		];

		string[] names = ["N.A", "N.G`1", "Top"];

		// Act
		ReferencedType[] created = [.. names.Select(x => IlTypeReferenceReader.CreateReference(LibraryName, library.GetTypeByMetadataName(x)!))];

		// Assert
		created
			.Should()
			.BeEquivalentTo(read);
	}

	/// <summary>
	/// <see cref="IlTypeReferenceReader.ReadTypes" />: each type of another assembly that the code names is read, a nested
	/// one as its outermost type; a constant names no type.
	/// </summary>
	[TestCaseSource(nameof(ReferenceSamples))]
	public void ReadTypes_Reads_The_Types_Of_Other_Assemblies(string source, params string[] expected)
	{
		// Arrange
		Compilation sample = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(source),
			references: [MetadataReference.CreateFromImage(CompilationFactory.Emit(CompileLibrary()))]);

		using MemoryStream image = new(CompilationFactory.Emit(sample));

		// Act
		string[] read =
		[
			.. IlTypeReferenceReader
				.ReadTypes(image)
				.Where(static x => x.AssemblyName == LibraryName)
				.Select(static x => x.FullName)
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
	/// Samples of code that names the types of the library, each with the full names of the types read.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferenceSamples()
	{
		yield return new TestCaseData("class C { N.A a = null!; }", "N.A")
			.SetName("{m}(type of a field)");

		yield return new TestCaseData("class C { void M() => N.A.M(); }", "N.A")
			.SetName("{m}(call)");

		yield return new TestCaseData("class C { N.A.Nested n = null!; }", "N.A")
			.SetName("{m}(nested type)");

		yield return new TestCaseData("class C { N.G<int> g = null!; }", "N.G`1")
			.SetName("{m}(generic type)");

		yield return new TestCaseData("class C { Top t = null!; }", "Top")
			.SetName("{m}(global namespace)");

		yield return new TestCaseData("class C { int M() => N.K.Field; }", "N.K")
			.SetName("{m}(static field)");

		yield return new TestCaseData("class C { int M() => N.K.Value; }")
			.SetName("{m}(constant)");
	}
	#endregion
}
