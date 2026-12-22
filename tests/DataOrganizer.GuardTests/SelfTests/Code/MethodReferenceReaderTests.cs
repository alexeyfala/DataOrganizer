using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="MethodReferenceReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MethodReferenceReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MethodReferenceReader.FindReferences" />: only the references to the given names are read.
	/// </summary>
	[Test]
	public void FindReferences_Leaves_Out_Other_Names()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { void M() { } void N() { } void A() { M(); N(); } }"));

		// Act
		MethodReference[] references = [.. MethodReferenceReader.FindReferences(compilation, ["M"])];

		// Assert
		references.Select(static x => x.Name)
			.Should()
			.Equal("M");
	}

	/// <summary>
	/// <see cref="MethodReferenceReader.FindReferences" />: a reference comes with the innermost type whose code names the
	/// method, and with none for code outside a type.
	/// </summary>
	[TestCaseSource(nameof(ReferrerSamples))]
	public void FindReferences_Takes_The_Type_That_Names_A_Method(string source, string? expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source), OutputKind.ConsoleApplication);

		// Act
		MethodReference[] references = [.. MethodReferenceReader.FindReferences(compilation, ["M"])];

		// Assert
		references.Select(static x => x.Referrer?.Name)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="MethodReferenceReader.Refers" />: a place that names the method counts for it.
	/// </summary>
	[TestCaseSource(nameof(ReferenceSamples))]
	public void Refers_Counts_The_Places_That_Name_The_Method(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		MethodReference[] references = [.. MethodReferenceReader.FindReferences(compilation, ["M"])];

		// Assert
		references.Where(x => MethodReferenceReader.Refers(x, method))
			.Should()
			.HaveCount(1);
	}

	/// <summary>
	/// <see cref="MethodReferenceReader.Refers" />: a place that names another member, and a documentation comment, do not
	/// count for the method.
	/// </summary>
	[TestCaseSource(nameof(NoReferenceSamples))]
	public void Refers_Leaves_What_Does_Not_Name_The_Method(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		MethodReference[] references = [.. MethodReferenceReader.FindReferences(compilation, ["M"])];

		// Assert
		references.Where(x => MethodReferenceReader.Refers(x, method))
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples where nothing names the method <c>M</c> of <c>C</c>.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReferenceSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public void M() { } }

			/// <see cref="C.M" />
			class D { }
			""")
			.SetName("{m}(cref)");

		yield return new TestCaseData("class C { public void M() { } } class D { void M() { } void N() => M(); }")
			.SetName("{m}(method of another type)");

		yield return new TestCaseData("class C { public void M() { } } class D { int M { get; } int N() => M; }")
			.SetName("{m}(property of the name)");
	}

	/// <summary>
	/// Samples where the method <c>M</c> of <c>C</c> is named once.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferenceSamples()
	{
		yield return new TestCaseData("class C { public void M() { } } class D { void N(C? c) => c?.M(); }")
			.SetName("{m}(call)");

		yield return new TestCaseData("class C { public static void M() { } } class D { System.Action N() => C.M; }")
			.SetName("{m}(delegate)");

		yield return new TestCaseData("class C { public void M() { } } class D { string N() => nameof(C.M); }")
			.SetName("{m}(nameof)");

		yield return new TestCaseData("class C { public static void M<T>(T a) { } } class D { void N() => C.M<int>(1); }")
			.SetName("{m}(generic method)");

		yield return new TestCaseData("static class C { public static void M(this int a) { } } class D { void N() => 1.M(); }")
			.SetName("{m}(extension method)");

		yield return new TestCaseData("class C { public void M(int a) { } } class D { void N(C c) => c.{|CS7036:M|}(); }")
			.SetName("{m}(call the compilation cannot bind)");

		yield return new TestCaseData("class C { public void M() { } } class D { void N() => {|CS0103:Unknown|}.M(); }")
			.SetName("{m}(name the compilation cannot tell)");
	}

	/// <summary>
	/// Samples where the method <c>M</c> is named once, each with the name of the type whose code names it.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferrerSamples()
	{
		yield return new TestCaseData(
			"""
			class C { public static void M() { } }
			class D { class E { static void Main() => C.M(); } }
			""",
			"E")
			.SetName("{m}(nested type)");

		yield return new TestCaseData(
			"""
			C.M();

			class C { public static void M() { } }
			""",
			null)
			.SetName("{m}(outside a type)");
	}
	#endregion
}
