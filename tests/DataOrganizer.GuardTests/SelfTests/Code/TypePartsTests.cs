using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="TypeParts" /> type.
/// </summary>
[TestFixture]
internal sealed class TypePartsTests
{
	#region Methods
	/// <summary>
	/// <see cref="TypeParts.Enumerate" />: the type of the field <c>F</c> gives itself and its type arguments, the element
	/// of an array and the target of a pointer, nested ones included, and a type parameter as itself.
	/// </summary>
	[TestCase("class A { } class C { A F = null!; }", "A")]
	[TestCase("class A { } class B<T> { } class C { B<A> F = null!; }", "B", "A")]
	[TestCase("class A { } class B<T> { } class C { B<B<A>>[] F = null!; }", "B", "B", "A")]
	[TestCase("struct S { } unsafe class C { S* F; }", "S")]
	[TestCase("class C<T> { T[] F = null!; }", "T")]
	public void Enumerate_Enumerates_The_Types_The_Type_Is_Made_Of(string source, params string[] expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		ITypeSymbol type = compilation
			.GetSymbolsWithName("F")
			.OfType<IFieldSymbol>()
			.Single()
			.Type;

		// Act
		string[] parts =
		[
			.. TypeParts
				.Enumerate(type)
				.Select(static x => x.Name)
		];

		// Assert
		parts
			.Should()
			.Equal(expected);
	}
	#endregion
}
