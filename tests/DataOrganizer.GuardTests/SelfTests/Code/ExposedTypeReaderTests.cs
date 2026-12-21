using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="ExposedTypeReader" /> type.
/// </summary>
[TestFixture]
internal sealed class ExposedTypeReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="ExposedTypeReader.FindTypes" />: the declared types that the visible part of the type <c>C</c> names
	/// are found once; its private and internal parts, the interfaces of a class and the type itself are left out.
	/// </summary>
	[TestCaseSource(nameof(ExposureSamples))]
	public void FindTypes_Finds_The_Types_The_Visible_Part_Names(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol type = compilation
			.GetSymbolsWithName("C")
			.OfType<INamedTypeSymbol>()
			.Single();

		// Act
		string[] found =
		[
			.. ExposedTypeReader
				.FindTypes(type)
				.Where(static x => x.Locations.Any(static location => location.IsInSource))
				.Select(static x => x.Name)
		];

		// Assert
		found
			.Should()
			.BeEquivalentTo(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples of a type <c>C</c>, each with the names of the declared types its visible part names.
	/// </summary>
	private static IEnumerable<TestCaseData> ExposureSamples()
	{
		yield return new TestCaseData("class B { } class C : B { }", "B")
			.SetName("{m}(base class)");

		yield return new TestCaseData("class B<T> { } class D { } class C : B<D> { }", "B", "D")
			.SetName("{m}(type argument of the base class)");

		yield return new TestCaseData("interface I { } interface C : I { }", "I")
			.SetName("{m}(base interface of an interface)");

		yield return new TestCaseData("interface I { } class C : I { }")
			.SetName("{m}(interface of a class)");

		yield return new TestCaseData("class D { } class C<T> where T : D { }", "D")
			.SetName("{m}(constraint)");

		yield return new TestCaseData("class D { } class E { } class F { } class C { public D M(E e) => null!; public F P { get; } = null!; }", "D", "E", "F")
			.SetName("{m}(public members)");

		yield return new TestCaseData("class D { } class E { } class C { protected D d = null!; protected internal E e = null!; }", "D", "E")
			.SetName("{m}(protected members)");

		yield return new TestCaseData("class D { } class E { } class C { private D d = null!; internal E e = null!; }")
			.SetName("{m}(private and internal members)");

		yield return new TestCaseData("class D { } class C { public event System.Action<D>? Changed; }", "D")
			.SetName("{m}(event)");

		yield return new TestCaseData("struct D { } class E { } unsafe class C { public D* P; public E[] A = null!; }", "D", "E")
			.SetName("{m}(pointer and array)");

		yield return new TestCaseData("class D { } class C { public void M<T>() where T : D { } }", "D")
			.SetName("{m}(constraint of a method)");

		yield return new TestCaseData("class D { } class C { public class N { public D d = null!; } }", "D")
			.SetName("{m}(public nested type)");

		yield return new TestCaseData("class D { } class C { private class N { public D d = null!; } }")
			.SetName("{m}(private nested type)");

		yield return new TestCaseData("class D { } interface I { D M(); } class C : I { D I.M() => null!; }")
			.SetName("{m}(explicit implementation)");

		yield return new TestCaseData("class C { public C M() => this; }")
			.SetName("{m}(the type itself)");
	}
	#endregion
}
