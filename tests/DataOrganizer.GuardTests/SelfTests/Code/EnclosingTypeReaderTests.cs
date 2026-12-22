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

	/// <summary>
	/// <see cref="EnclosingTypeReader.IsInside" />: the type of a field of <c>C</c> lies inside <c>A</c> when it is
	/// <c>A</c> or a type nested in it at any depth, not when it derives from it.
	/// </summary>
	[TestCase("a", true)]
	[TestCase("b", true)]
	[TestCase("e", true)]
	[TestCase("d", false)]
	public void IsInside_Counts_The_Owner_And_The_Types_Nested_In_It(string fieldName, bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(
			"""
			class A<T> { public class B { public class E { } } }
			class D : A<int> { }
			class C { A<int> a = null!; A<int>.B b = null!; A<int>.B.E e = null!; D d = null!; }
			"""));

		INamedTypeSymbol type = (INamedTypeSymbol)compilation
			.GetTypeByMetadataName("C")!
			.GetMembers(fieldName)
			.OfType<IFieldSymbol>()
			.Single()
			.Type;

		// Act
		bool isInside = EnclosingTypeReader.IsInside(type, compilation.GetTypeByMetadataName("A`1")!);

		// Assert
		isInside
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="EnclosingTypeReader.IsInside" />: code outside a type lies outside every type.
	/// </summary>
	[Test]
	public void IsInside_Leaves_Out_Code_Outside_A_Type()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse("class C { }"));

		// Act
		bool isInside = EnclosingTypeReader.IsInside(null, compilation.GetTypeByMetadataName("C")!);

		// Assert
		isInside
			.Should()
			.BeFalse();
	}
	#endregion
}
