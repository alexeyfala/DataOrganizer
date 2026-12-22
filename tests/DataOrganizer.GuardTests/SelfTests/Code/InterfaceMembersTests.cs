using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="InterfaceMembers" /> type.
/// </summary>
[TestFixture]
internal sealed class InterfaceMembersTests
{
	#region Methods
	/// <summary>
	/// <see cref="InterfaceMembers.IsImplementation" />: the member <c>M</c> of <c>C</c> that implements a method or a
	/// property of an interface of its type or of a derived one is an implementation; a member that implements none is
	/// not.
	/// </summary>
	[TestCase("interface I { void M(); } class C : I { public void M() { } }", true)]
	[TestCase("interface I { int M { get; } } class C : I { public int M => 0; }", true)]
	[TestCase("interface I { int M { get; } } class C { public int M => 0; } class D : C, I { }", true)]
	[TestCase("interface I { int M { get; } } class C<T> { public int M => 0; } class D : C<int>, I { }", true)]
	[TestCase("interface I { int M { get; } } class C { public int M => 0; } class D : C, I { public new int M => 0; }", false)]
	[TestCase("interface I { void N(); } class C : I { public void M() { } public void N() { } }", false)]
	[TestCase("class C { public void M() { } }", false)]
	public void IsImplementation_Tells_Whether_The_Member_Implements_An_Interface(string source, bool expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse(source));

		INamedTypeSymbol[] types = [.. DeclaredTypeReader.FindTypes(compilation)];

		ISymbol member = types
			.Single(static x => x.Name == "C")
			.GetMembers("M")
			.Single();

		// Act
		bool implements = InterfaceMembers.IsImplementation(member, types);

		// Assert
		implements
			.Should()
			.Be(expected);
	}
	#endregion
}
