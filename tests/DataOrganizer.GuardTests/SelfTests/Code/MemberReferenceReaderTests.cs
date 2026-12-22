using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="MemberReferenceReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MemberReferenceReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MemberReferenceReader.FindMembers" />: each declared member the code names or reaches is found once, an
	/// accessor as its property and a member of a generic type as the member of its definition.
	/// </summary>
	[TestCaseSource(nameof(ReferenceSamples))]
	public void FindMembers_Finds_The_Members_The_Code_Names_Or_Reaches(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		string[] found =
		[
			.. MemberReferenceReader
				.FindMembers(compilation)
				.Select(static x => $"{x.ContainingType.Name}.{x.Name}")
		];

		// Assert
		found
			.Should()
			.BeEquivalentTo(expected);
	}

	/// <summary>
	/// <see cref="MemberReferenceReader.FindMembers" />: code that reaches no declared member, or names one only in a
	/// documentation comment, gives none.
	/// </summary>
	[TestCaseSource(nameof(NoReferenceSamples))]
	public void FindMembers_Leaves_Out_What_Reaches_No_Member(string source)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		ISymbol[] found = [.. MemberReferenceReader.FindMembers(compilation)];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MemberReferenceReader.FindMembers" />: only the files under the given path are searched.
	/// </summary>
	[TestCase("src/Sample.cs", 1)]
	[TestCase("tests/Sample.cs", 0)]
	public void FindMembers_Searches_Only_The_Files_Under_The_Path(string filePath, int count)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class A { public static void M() { } } class C { void N() => A.M(); }"),
			filePath: filePath);

		// Act
		ISymbol[] found = [.. MemberReferenceReader.FindMembers(compilation, "src/")];

		// Assert
		found
			.Should()
			.HaveCount(count);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of code that reaches no declared member.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReferenceSamples()
	{
		yield return new TestCaseData("class C { void M(int p) { int l = p; l++; } }")
			.SetName("{m}(local and parameter)");

		yield return new TestCaseData(
			"""
			class A
			{
				public void M() { }
			}

			/// <summary>
			/// Calls <see cref="A.M" />.
			/// </summary>
			class C { }
			""")
			.SetName("{m}(documentation comment)");
	}

	/// <summary>
	/// Samples of code that names or reaches declared members, each with the members found as type and name.
	/// </summary>
	private static IEnumerable<TestCaseData> ReferenceSamples()
	{
		yield return new TestCaseData("class A { public void M() { } } class C { void N(A a) => a.M(); }", "A.M")
			.SetName("{m}(method)");

		yield return new TestCaseData("class A { public int P { get; set; } } class C { int N(A a) => a.P; }", "A.P")
			.SetName("{m}(property read)");

		yield return new TestCaseData("class A { public int P { get; set; } } class C { void N(A a) => a.P = 1; }", "A.P")
			.SetName("{m}(property write)");

		yield return new TestCaseData("class A { public static int F; } class C { int N() => A.F; }", "A.F")
			.SetName("{m}(field)");

		yield return new TestCaseData("class A { public event System.Action? E; } class C { void N(A a) => a.E += null; }", "A.E")
			.SetName("{m}(event)");

		yield return new TestCaseData("static class X { public static void M(this int i) { } } class C { void N() => 1.M(); }", "X.M")
			.SetName("{m}(extension method)");

		yield return new TestCaseData("class A<T> { public void M() { } } class C { void N(A<int> a) => a.M(); }", "A.M")
			.SetName("{m}(member of a generic type)");

		yield return new TestCaseData("class A { public int P { get; set; } } class C { string N() => nameof(A.P); }", "A.P")
			.SetName("{m}(nameof)");

		yield return new TestCaseData("class A { public A(int i) { } } class C { object N() => new A(1); }", "A..ctor")
			.SetName("{m}(new)");

		yield return new TestCaseData("class A { public A(int i) { } } class C { A N() => new(1); }", "A..ctor")
			.SetName("{m}(target-typed new)");

		yield return new TestCaseData("class A { public A(int i) { } } class C : A { public C() : base(1) { } }", "A..ctor")
			.SetName("{m}(base constructor call)");

		yield return new TestCaseData("class A { public A(int i) { } } class C(int i) : A(i) { }", "A..ctor")
			.SetName("{m}(base type of a primary constructor)");

		yield return new TestCaseData("class A { } class C : A { }", "A..ctor")
			.SetName("{m}(implicit base constructor)");

		yield return new TestCaseData("class AAttribute : System.Attribute { public AAttribute(int i) { } } [A(1)] class C { }", "AAttribute..ctor")
			.SetName("{m}(attribute)");

		yield return new TestCaseData("class A { public static A operator +(A a, A b) => a; } class C { A N(A a) => a + a; }", "A.op_Addition")
			.SetName("{m}(operator)");

		yield return new TestCaseData("class A { public static implicit operator int(A a) => 0; } class C { int N(A a) => a; }", "A.op_Implicit")
			.SetName("{m}(implicit conversion)");

		yield return new TestCaseData(
			"""
			class E
			{
				public int Current => 0;

				public bool MoveNext() => false;
			}

			class A
			{
				public E GetEnumerator() => new();
			}

			class C
			{
				void N(A a)
				{
					foreach (int i in a) { }
				}
			}
			""",
			"A.GetEnumerator",
			"E.Current",
			"E.MoveNext",
			"E..ctor")
			.SetName("{m}(foreach)");

		yield return new TestCaseData(
			"""
			class W : System.Runtime.CompilerServices.INotifyCompletion
			{
				public bool IsCompleted => true;

				public void GetResult() { }

				public void OnCompleted(System.Action continuation) { }
			}

			class A
			{
				public W GetAwaiter() => new();
			}

			class C
			{
				async System.Threading.Tasks.Task N(A a) => await a;
			}
			""",
			"A.GetAwaiter",
			"W.GetResult",
			"W.IsCompleted",
			"W..ctor")
			.SetName("{m}(await)");

		yield return new TestCaseData(
			"""
			class A : System.Collections.IEnumerable
			{
				public void Add(int i) { }

				public System.Collections.IEnumerator GetEnumerator() => null!;
			}

			class C
			{
				A N() => new A { 1 };
			}
			""",
			"A.Add",
			"A..ctor")
			.SetName("{m}(collection initializer)");

		yield return new TestCaseData("class A { public virtual void M() { } } class C : A { public override void M() { } }", "A.M", "A..ctor")
			.SetName("{m}(override)");
	}
	#endregion
}
