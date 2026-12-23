using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis.CSharp;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="TypeHierarchy" /> type.
/// </summary>
[TestFixture]
internal sealed class TypeHierarchyTests
{
	#region Methods
	/// <summary>
	/// <see cref="TypeHierarchy.DerivesFrom" />: the type <c>C</c> derives from itself, from its base classes and from the
	/// definition of a generic one; not from an unrelated type.
	/// </summary>
	[TestCase("class C { }", "C", true)]
	[TestCase("class B { } class C : B { }", "B", true)]
	[TestCase("class A { } class B : A { } class C : B { }", "A", true)]
	[TestCase("class B<T> { } class C : B<int> { }", "B`1", true)]
	[TestCase("class B { } class C { }", "B", false)]
	public void DerivesFrom_Tells_Whether_The_Type_Is_Or_Derives_From_Another(
		string source,
		string baseName,
		bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		// Act
		bool derives = TypeHierarchy.DerivesFrom(compilation.GetTypeByMetadataName("C")!, compilation.GetTypeByMetadataName(baseName)!);

		// Assert
		derives
			.Should()
			.Be(expected);
	}
	#endregion
}
