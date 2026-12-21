using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="TypeReferenceReader" /> type.
/// </summary>
[TestFixture]
internal sealed class TypeReferenceReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="TypeReferenceReader.FindTypes" />: each declared type the code names or reaches through a member is
	/// found once, a nested one as its outermost type and a generic one as its definition.
	/// </summary>
	[TestCaseSource(nameof(ReferenceSamples))]
	public void FindTypes_Finds_The_Types_The_Code_Names_Or_Reaches(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		string[] found =
		[
			.. TypeReferenceReader
				.FindTypes(compilation)
				.Where(static x => x.Locations.Any(static location => location.IsInSource))
				.Select(static x => x.Name)
		];

		// Assert
		found
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="TypeReferenceReader.FindTypes" />: code that names no declared type, or names one only in a
	/// documentation comment, gives none.
	/// </summary>
	[TestCaseSource(nameof(NoReferenceSamples))]
	public void FindTypes_Leaves_Out_What_Names_No_Type(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		INamedTypeSymbol[] found =
		[
			.. TypeReferenceReader
				.FindTypes(compilation)
				.Where(static x => x.Locations.Any(static location => location.IsInSource))
		];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="TypeReferenceReader.FindTypes" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindTypes_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class A { } class C { A a = null!; }"),
			filePath: filePath);

		// Act
		INamedTypeSymbol[] found = [.. TypeReferenceReader.FindTypes(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of code that names no declared type.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReferenceSamples()
	{
		yield return new TestCaseData("class C { void M(int p) { int l = p; l++; } }")
			.SetName("{m}(local and parameter)");

		yield return new TestCaseData(
			"""
			class A { }

			/// <summary>
			/// Holds <see cref="A" />.
			/// </summary>
			class C { }
			""")
			.SetName("{m}(documentation comment)");
	}

	/// <summary>
	/// Samples of code that names or reaches declared types, each with the names of the types found.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferenceSamples()
	{
		yield return new TestCaseData("class A { } class C { A a = null!; A b = null!; }", "A")
			.SetName("{m}(type name)");

		yield return new TestCaseData("class A { public static void M() { } } class C { void N() => A.M(); }", "A")
			.SetName("{m}(static member)");

		yield return new TestCaseData("static class E { public static void X(this int i) { } } class C { void N() => 1.X(); }", "E")
			.SetName("{m}(extension method)");

		yield return new TestCaseData("class A { public const int V = 1; } class C { int N() => A.V; }", "A")
			.SetName("{m}(constant)");

		yield return new TestCaseData("class A { } class C { string N() => nameof(A); }", "A")
			.SetName("{m}(nameof)");

		yield return new TestCaseData("class A { public class B { } } class C { A.B b = null!; }", "A")
			.SetName("{m}(nested type)");

		yield return new TestCaseData("class A<T> { } class C { A<int> a = null!; }", "A")
			.SetName("{m}(generic type)");

		yield return new TestCaseData("class A { } class C { System.Collections.Generic.List<A> l = null!; }", "A")
			.SetName("{m}(type argument)");

		yield return new TestCaseData("class AAttribute : System.Attribute { } [A] class C { }", "AAttribute")
			.SetName("{m}(attribute)");
	}
	#endregion
}
