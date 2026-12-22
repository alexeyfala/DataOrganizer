using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis.CSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="DocumentationIdWriter" /> type.
/// </summary>
[TestFixture]
internal sealed class DocumentationIdWriterTests
{
	#region Data
	/// <summary>
	/// Members a type declares itself, static or not, public or not.
	/// </summary>
	private const BindingFlags DeclaredMembers = BindingFlags.DeclaredOnly
		| BindingFlags.Instance
		| BindingFlags.Static
		| BindingFlags.Public
		| BindingFlags.NonPublic;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DocumentationIdWriter.Write" />: the id of a method of a loaded assembly is the one Roslyn gives its
	/// declaration.
	/// </summary>
	[TestCaseSource(nameof(MethodSamples))]
	public void Write_Gives_The_Id_Of_The_Declaration(
		string source,
		string typeName,
		string methodName)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		string expected = compilation
			.GetTypeByMetadataName(typeName)!
			.GetMembers(methodName)
			.Single()
			.GetDocumentationCommentId()!;

		MethodInfo method = CompilationFactory
			.LoadAssembly(compilation)
			.GetType(typeName)!
			.GetMethod(methodName, DeclaredMembers)!;

		// Act
		string id = DocumentationIdWriter.Write(method);

		// Assert
		id
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="DocumentationIdWriter.WriteType" />: the id of a type of a loaded assembly is the one Roslyn gives its
	/// declaration.
	/// </summary>
	[TestCase("class C { }", "C")]
	[TestCase("namespace N { class C<T> { } }", "N.C`1")]
	[TestCase("namespace N { class O<T> { class C { class I<U> { } } } }", "N.O`1+C+I`1")]
	public void WriteType_Gives_The_Id_Of_The_Declaration(string source, string typeName)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		string expected = compilation
			.GetTypeByMetadataName(typeName)!
			.GetDocumentationCommentId()!;

		Type type = CompilationFactory
			.LoadAssembly(compilation)
			.GetType(typeName)!;

		// Act
		string id = DocumentationIdWriter.WriteType(type);

		// Assert
		id
			.Should()
			.Be(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of methods of every shape of a declaration and of a parameter, each with the metadata name of its type and
	/// its own name.
	/// </summary>
	private static IEnumerable<TestCaseData> MethodSamples()
	{
		yield return new TestCaseData("class C { void M() { } }", "C", "M")
			.SetName("{m}(no parameters)");

		yield return new TestCaseData("namespace N { class C { void M() { } } }", "N.C", "M")
			.SetName("{m}(namespace)");

		yield return new TestCaseData("class C { void M(int a, string b) { } }", "C", "M")
			.SetName("{m}(parameters)");

		yield return new TestCaseData("class C { void M(ref int a, out int b, in int c) { b = 0; } }", "C", "M")
			.SetName("{m}(references)");

		yield return new TestCaseData("class C { void M(int[] a, int[,] b, int[][] c, params string[] d) { } }", "C", "M")
			.SetName("{m}(arrays)");

		yield return new TestCaseData("class C { void M(int? a) { } }", "C", "M")
			.SetName("{m}(nullable value)");

		yield return new TestCaseData("unsafe class C { void M(int* a, byte** b) { } }", "C", "M")
			.SetName("{m}(pointers)");

		yield return new TestCaseData(
			"class C { void M(System.Collections.Generic.List<string> a, System.Collections.Generic.Dictionary<int, string[]> b) { } }",
			"C",
			"M")
			.SetName("{m}(generic types)");

		yield return new TestCaseData("class C { void M<T, U>(T a, System.Collections.Generic.List<U> b) { } }", "C", "M")
			.SetName("{m}(generic method)");

		yield return new TestCaseData("class C<T> { void M<U>(T a, U b, System.Collections.Generic.List<T> c) { } }", "C`1", "M")
			.SetName("{m}(generic method of a generic type)");

		yield return new TestCaseData("class O { class C { void M() { } } }", "O+C", "M")
			.SetName("{m}(nested type)");

		yield return new TestCaseData("class O<T> { class C { void M(T a) { } } }", "O`1+C", "M")
			.SetName("{m}(type nested in a generic type)");

		yield return new TestCaseData("class O<T> { public class I { } } class C { void M(O<int>.I a) { } }", "C", "M")
			.SetName("{m}(parameter nested in a generic type)");

		yield return new TestCaseData("static class C { static void M(this int a) { } }", "C", "M")
			.SetName("{m}(extension method)");

		yield return new TestCaseData("class C { public static C operator +(C a, C b) => a; }", "C", "op_Addition")
			.SetName("{m}(operator)");

		yield return new TestCaseData("class C { public static implicit operator int(C c) => 0; }", "C", "op_Implicit")
			.SetName("{m}(conversion)");
	}
	#endregion
}
