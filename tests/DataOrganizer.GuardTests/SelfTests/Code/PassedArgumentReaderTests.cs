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
/// Tests of <see cref="PassedArgumentReader" /> type.
/// </summary>
[TestFixture]
internal sealed class PassedArgumentReaderTests
{
	#region Data
	/// <summary>
	/// A type whose method <c>M</c> takes a required parameter and three optional ones, the last a cancellation token.
	/// </summary>
	private const string Callee = "class C { public void M(int a, int b = 1, string? c = null, System.Threading.CancellationToken d = default) { } }";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a call of a name the compilation cannot tell comes with the name
	/// only.
	/// </summary>
	[Test]
	public void FindCalls_Gives_The_Name_Of_A_Call_It_Cannot_Tell()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class D { void N() => {|CS0103:Unknown|}(1); }"));

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls.Select(static x => x.Name)
			.Should()
			.Equal("Unknown");

		calls.Select(static x => x.Method)
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a method taken as a delegate may be given every parameter.
	/// </summary>
	[Test]
	public void FindCalls_May_Give_Every_Parameter_Through_A_Delegate()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { public void M(int a = 1) { } } class D { System.Action<int> N(C c) => c.M; }"));

		IMethodSymbol declared = CompilationFactory.GetMethod(compilation, "M");

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls.Select(static x => x.Method)
			.Should()
			.Equal(declared);

		calls.Select(static x => x.Passed)
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a <c>nameof</c> calls nothing.
	/// </summary>
	[Test]
	public void FindCalls_Reads_No_Call_From_A_Nameof()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { public void M() { } } class D { string N() => nameof(C.M); }"));

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a call the compilation cannot bind comes with the method it may
	/// mean and the parameters its arguments name by place or by name; the receiver of an extension method is the first.
	/// </summary>
	[TestCaseSource(nameof(UnboundSamples))]
	public void FindCalls_Reads_The_Arguments_Of_An_Unbound_Call(string source, params int[] passed)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol declared = CompilationFactory.GetMethod(compilation, "M");

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls.Select(static x => x.Method)
			.Should()
			.Equal(declared);

		calls.Single().Passed
			.Should()
			.Equal(passed);
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a call of a generic method or of a reduced extension method names
	/// the method as declared; the receiver of an extension method is its first parameter.
	/// </summary>
	[TestCaseSource(nameof(DeclaredSamples))]
	public void FindCalls_Reads_The_Method_As_Declared(string source, params int[] passed)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol declared = CompilationFactory.GetMethod(compilation, "M");

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls.Select(static x => x.Method)
			.Should()
			.Equal(declared);

		calls.Single().Passed
			.Should()
			.Equal(passed);
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindCalls_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class C { void M() { } void N() => M(); }"),
			filePath: filePath);

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation, "src/")];

		// Assert
		calls
			.Should()
			.HaveCount(count);
	}

	/// <summary>
	/// <see cref="PassedArgumentReader.FindCalls" />: a call gives the parameters it passes by place or by name, and no
	/// parameter whose value it leaves out or gives as its default: <c>default</c>, a constant equal to the default, or
	/// the token that cancels nothing.
	/// </summary>
	[TestCaseSource(nameof(PassedSamples))]
	public void FindCalls_Takes_The_Parameters_The_Call_Gives(string call, params int[] passed)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse($"{Callee} class D {{ void N(C c, System.Threading.CancellationToken t) => {call}; }}"));

		// Act
		MethodCall[] calls = [.. PassedArgumentReader.FindCalls(compilation)];

		// Assert
		calls.Single().Passed
			.Should()
			.Equal(passed);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples that call the method <c>M</c> of <c>C</c> through a constructed or a reduced form, each with the
	/// parameters the call gives.
	/// </summary>
	private static IEnumerable<TestCaseData> DeclaredSamples()
	{
		yield return new TestCaseData("class C { public static void M<T>() { } } class D { void N() => C.M<int>(); }")
			.SetName("{m}(generic method)");

		yield return new TestCaseData("static class C { public static void M(this int a, int b = 1) { } } class D { void N() => 0.M(2); }", 0, 1)
			.SetName("{m}(extension method)");
	}

	/// <summary>
	/// Calls of the method <c>M</c> of <c>C</c>, each with the parameters it gives.
	/// </summary>
	private static IEnumerable<TestCaseData> PassedSamples()
	{
		yield return new TestCaseData("c.M(0)", 0)
			.SetName("{m}(required only)");

		yield return new TestCaseData("c.M(0, 2)", 0, 1)
			.SetName("{m}(by place)");

		yield return new TestCaseData("c.M(0, c: \"x\")", 0, 2)
			.SetName("{m}(by name)");

		yield return new TestCaseData("c.M(0, 1)", 0)
			.SetName("{m}(constant equal to the default)");

		yield return new TestCaseData("c.M(0, default)", 0)
			.SetName("{m}(default)");

		yield return new TestCaseData("c.M(0, c: null)", 0)
			.SetName("{m}(null)");

		yield return new TestCaseData("c.M(0, d: System.Threading.CancellationToken.None)", 0)
			.SetName("{m}(token that cancels nothing)");

		yield return new TestCaseData("c.M(0, d: t)", 0, 3)
			.SetName("{m}(token)");
	}

	/// <summary>
	/// Calls of the method <c>M</c> of <c>C</c> that the compilation cannot bind, each with the parameters its arguments
	/// name.
	/// </summary>
	private static IEnumerable<TestCaseData> UnboundSamples()
	{
		yield return new TestCaseData("class C { public void M(int a = 1, int b = 2) { } } class D { void N(C c) => c.M({|CS1503:\"a\"|}); }", 0)
			.SetName("{m}(by place)");

		yield return new TestCaseData("class C { public void M(int a = 1, int b = 2) { } } class D { void N(C c) => c.M(b: {|CS1503:\"a\"|}); }", 1)
			.SetName("{m}(by name)");

		yield return new TestCaseData(
			"static class C { public static void M(this int a, int b = 1) { } } class D { void N() => 0.M({|CS1503:\"a\"|}); }",
			0,
			1)
			.SetName("{m}(extension method)");
	}
	#endregion
}
