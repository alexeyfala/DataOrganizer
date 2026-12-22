using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="CallTargetReader" /> type.
/// </summary>
[TestFixture]
internal sealed class CallTargetReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="CallTargetReader.FindTargets" />: the calls of the method <c>M</c> of <c>C</c>, of the members it
	/// overrides and of the interface members that one of these implements for its type or a derived one run it; a member
	/// of the name that none of them implements does not.
	/// </summary>
	[TestCaseSource(nameof(TargetSamples))]
	public void FindTargets_Finds_The_Members_Whose_Calls_Run_The_Method(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		string[] targets =
		[
			.. CallTargetReader
				.FindTargets(method, types)
				.Select(static x => $"{x.ContainingType.Name}.{x.Name}")
		];

		// Assert
		targets
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="CallTargetReader.IsCalled" />: a call of the method or of the interface member it implements runs it, an
	/// accessor too; a call of another member does not.
	/// </summary>
	[TestCase("class C { public void M() { } }", "M", "M:C.M", true)]
	[TestCase("interface I { void M(); } class C : I { public void M() { } }", "M", "M:I.M", true)]
	[TestCase("interface I { int P { get; } } class C : I { public int P => 0; }", "get_P", "M:I.get_P", true)]
	[TestCase("class C { public void M() { } public void N() { } }", "M", "M:C.N", false)]
	public void IsCalled_Tells_Whether_The_Call_Runs_The_Method(
		string source,
		string name,
		string calledId,
		bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, name);

		HashSet<string> calledIds = [calledId];

		// Act
		bool isCalled = CallTargetReader.IsCalled(method, types, calledIds);

		// Assert
		isCalled
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="CallTargetReader.ServesLibrary" />: a method that overrides or implements a member of a library, for its
	/// type or a derived one, serves it; one that only serves the code does not.
	/// </summary>
	[TestCase("class C { public override string ToString() => string.Empty; }", "ToString", true)]
	[TestCase("class C : System.IDisposable { public void Dispose() { } }", "Dispose", true)]
	[TestCase("class C { public void Dispose() { } } class D : C, System.IDisposable { }", "Dispose", true)]
	[TestCase("interface I { void M(); } class C : I { public void M() { } }", "M", false)]
	[TestCase("class C { public void M() { } }", "M", false)]
	public void ServesLibrary_Tells_Whether_A_Library_May_Call_The_Method(
		string source,
		string name,
		bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, name);

		// Act
		bool serves = CallTargetReader.ServesLibrary(method, types);

		// Assert
		serves
			.Should()
			.Be(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples with the method <c>M</c> of <c>C</c>, each with the members whose calls run it, the method first.
	/// </summary>
	private static IEnumerable<TestCaseData> TargetSamples()
	{
		yield return new TestCaseData("class C { public void M() { } }", "C.M")
			.SetName("{m}(method)");

		yield return new TestCaseData(
			"class A { public virtual void M() { } } class B : A { public override void M() { } } class C : B { public override void M() { } }",
			"C.M",
			"B.M",
			"A.M")
			.SetName("{m}(overrides)");

		yield return new TestCaseData("interface I { void M(); } class C : I { public void M() { } }", "C.M", "I.M")
			.SetName("{m}(interface)");

		yield return new TestCaseData("interface I<T> { void M(T a); } class C : I<int> { public void M(int a) { } }", "C.M", "I.M")
			.SetName("{m}(generic interface)");

		yield return new TestCaseData("interface I { void M(); } class C { public void M() { } } class D : C, I { }", "C.M", "I.M")
			.SetName("{m}(interface of a derived type)");

		yield return new TestCaseData(
			"interface I { void M(); } abstract class B : I { public abstract void M(); } class C : B { public override void M() { } }",
			"C.M",
			"B.M",
			"I.M")
			.SetName("{m}(interface of a base type)");

		yield return new TestCaseData("interface I { void M(); } class C { public void M() { } } class D : I { public void M() { } }", "C.M")
			.SetName("{m}(interface of another type)");

		yield return new TestCaseData("interface I { void M(); } class C { public void M() { } } class D : C, I { public new void M() { } }", "C.M")
			.SetName("{m}(interface implemented by a derived method)");
	}
	#endregion
}
