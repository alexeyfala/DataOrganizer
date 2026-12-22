using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="PrimaryConstructorMembers" /> type.
/// </summary>
[TestFixture]
internal sealed class PrimaryConstructorMembersTests
{
	#region Methods
	/// <summary>
	/// <see cref="PrimaryConstructorMembers.IsDeclaredByParameters" />: the primary constructor of a class or a record and
	/// the positional property of a record are declared by the parameter list of <c>C</c>; a declared constructor and
	/// a property of the body are not.
	/// </summary>
	[TestCase("record C(int M);", "M", true)]
	[TestCase("record C(int P);", ".ctor", true)]
	[TestCase("class C(int p) { }", ".ctor", true)]
	[TestCase("record C(int P) { public int M { get; } = P; }", "M", false)]
	[TestCase("class C { public C() { } }", ".ctor", false)]
	public void IsDeclaredByParameters_Tells_Whether_The_Parameter_List_Declares_The_Member(
		string source,
		string name,
		bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		ISymbol member = compilation
			.GetTypeByMetadataName("C")!
			.GetMembers(name)
			.First(static x => !x.IsImplicitlyDeclared);

		// Act
		bool declared = PrimaryConstructorMembers.IsDeclaredByParameters(member);

		// Assert
		declared
			.Should()
			.Be(expected);
	}
	#endregion
}
