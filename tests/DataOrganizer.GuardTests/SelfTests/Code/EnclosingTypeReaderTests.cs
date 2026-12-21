using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="EnclosingTypeReader" /> type.
/// </summary>
[TestFixture]
internal sealed class EnclosingTypeReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="EnclosingTypeReader.FindOutermost" />: the type of a field of <c>C</c> gives its outermost type, the
	/// type itself when it is not nested, as declared.
	/// </summary>
	[TestCase("b", "A`1")]
	[TestCase("a", "A`1")]
	[TestCase("d", "D")]
	public void FindOutermost_Finds_The_Outermost_Declared_Type(string fieldName, string expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class A<T> { public class B { } } class D { } class C { A<int>.B b = null!; A<int> a = null!; D d = null!; }"));

		INamedTypeSymbol type = (INamedTypeSymbol)compilation
			.GetTypeByMetadataName("C")!
			.GetMembers(fieldName)
			.OfType<IFieldSymbol>()
			.Single()
			.Type;

		// Act
		INamedTypeSymbol outermost = EnclosingTypeReader.FindOutermost(type);

		// Assert
		outermost
			.Should()
			.Be(compilation.GetTypeByMetadataName(expected));
	}
	#endregion
}
