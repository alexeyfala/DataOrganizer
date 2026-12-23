using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="AttributeReader" /> type.
/// </summary>
[TestFixture]
internal sealed class AttributeReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="AttributeReader.HasAttribute" />: an attribute is found by its name in any list of the type, written
	/// with or without its namespace and its suffix; an attribute of a member or of another name does not count.
	/// </summary>
	[TestCase("[SecondAttribute] class Sut { }", true)]
	[TestCase("[Some.Space.Second(1)] class Sut { }", true)]
	[TestCase("[Other, Second] class Sut { }", true)]
	[TestCase("[Other][Second] class Sut { }", true)]
	[TestCase("[Other] class Sut { }", false)]
	[TestCase("class Sut { [Second] int _a; }", false)]
	public void HasAttribute_Finds_An_Attribute_Of_The_Type_By_Its_Name(string code, bool expected)
	{
		// Arrange
		TypeDeclarationSyntax type = CSharpSyntaxTree
			.ParseText(code)
			.GetRoot()
			.DescendantNodes()
			.OfType<TypeDeclarationSyntax>()
			.Single();

		// Act
		bool result = AttributeReader.HasAttribute(type, "First", "Second");

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion
}
