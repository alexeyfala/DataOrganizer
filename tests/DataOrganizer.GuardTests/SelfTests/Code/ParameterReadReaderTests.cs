using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="ParameterReadReader" /> type.
/// </summary>
[TestFixture]
internal sealed class ParameterReadReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="ParameterReadReader.FindUnread" />: a parameter that the body does not name, only names, only writes or
	/// hides behind another symbol of its name is found.
	/// </summary>
	[TestCaseSource(nameof(UnreadSamples))]
	public void FindUnread_Finds_The_Parameter_The_Body_Does_Not_Read(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		IParameterSymbol[] unread = [.. ParameterReadReader.FindUnread(compilation, method)];

		// Assert
		unread.Select(static x => x.Name)
			.Should()
			.Equal("a");
	}

	/// <summary>
	/// <see cref="ParameterReadReader.FindUnread" />: a parameter that the body uses, one that the caller gets back and
	/// one of a method without a body are not found.
	/// </summary>
	[TestCaseSource(nameof(ReadSamples))]
	public void FindUnread_Leaves_The_Parameter_The_Body_Uses(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		IMethodSymbol method = CompilationFactory.GetMethod(compilation, "M");

		// Act
		IParameterSymbol[] unread = [.. ParameterReadReader.FindUnread(compilation, method)];

		// Assert
		unread
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples where the method <c>M</c> of <c>C</c> has no parameter that its body does not use.
	/// </summary>
	private static IEnumerable<TestCaseData> ReadSamples()
	{
		yield return new TestCaseData("class C { int M(int a) { return a; } }")
			.SetName("{m}(block)");

		yield return new TestCaseData("class C { int M(int a) => a; }")
			.SetName("{m}(expression)");

		yield return new TestCaseData("class C { void M(int a) { _ = a; } }")
			.SetName("{m}(discard)");

		yield return new TestCaseData("class C { void M(int a) { a++; } }")
			.SetName("{m}(increment)");

		yield return new TestCaseData("class C { System.Func<int> M(int a) => () => a; }")
			.SetName("{m}(lambda)");

		yield return new TestCaseData("class C { int M(int a) { return N(); int N() => a; } }")
			.SetName("{m}(local function)");

		yield return new TestCaseData(
			"""
			class B { public virtual void M(int a) { } }
			class C : B { public override void M(int a) => base.M(a); }
			""")
			.SetName("{m}(argument of the overridden method)");

		yield return new TestCaseData("class C { void M(int a) { {|CS0103:Unknown|}(a); } }")
			.SetName("{m}(argument of a method the compilation cannot tell)");

		yield return new TestCaseData("class C { void M(int a) { {|CS0103:Unknown|}(() => a); } }")
			.SetName("{m}(lambda in a call the compilation cannot tell)");

		yield return new TestCaseData("class C { void M(out int a) { a = 1; } }")
			.SetName("{m}(out)");

		yield return new TestCaseData("class C { void M(ref int a) { a = 1; } }")
			.SetName("{m}(write of a ref parameter)");

		yield return new TestCaseData("abstract class C { public abstract void M(int a); }")
			.SetName("{m}(no body)");
	}

	/// <summary>
	/// Samples where the body of the method <c>M</c> of <c>C</c> does not read the parameter <c>a</c>, and only it.
	/// </summary>
	private static IEnumerable<TestCaseData> UnreadSamples()
	{
		yield return new TestCaseData("class C { int M(int a, int b) { return b; } }")
			.SetName("{m}(block)");

		yield return new TestCaseData("class C { int M(int a, int b) => b; }")
			.SetName("{m}(expression)");

		yield return new TestCaseData("class C { string M(int a) => nameof(a); }")
			.SetName("{m}(nameof)");

		yield return new TestCaseData("class C { void M(int a) { a = 1; } }")
			.SetName("{m}(write)");

		yield return new TestCaseData("class C { void M(ref int a) { } }")
			.SetName("{m}(ref parameter)");

		yield return new TestCaseData("class C { void M(int a) { N(a: 1); } void N(int a) { } }")
			.SetName("{m}(name of an argument)");

		yield return new TestCaseData("class C { System.Func<int, int> M(int a) => a => a; }")
			.SetName("{m}(parameter of a lambda)");
	}
	#endregion
}
