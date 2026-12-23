using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="RegionReader" /> type.
/// </summary>
[TestFixture]
internal sealed class RegionReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="RegionReader.FindRegion" />: a member is held by the innermost region still open above it; a region of
	/// the type around its own type does not count.
	/// </summary>
	[TestCase("_before", null)]
	[TestCase("_outer", "Outer")]
	[TestCase("_inner", "Inner")]
	[TestCase("_again", "Outer")]
	[TestCase("_nested", null)]
	[TestCase("_after", null)]
	public void FindRegion_Finds_The_Innermost_Region_Of_The_Own_Type(string field, string? expected)
	{
		// Arrange
		FieldDeclarationSyntax member = CSharpSyntaxTree
			.ParseText(
				"""
				class C
				{
					int _before;

					#region Outer
					int _outer;

					#region Inner
					int _inner;
					#endregion

					int _again;

					class Nested
					{
						int _nested;
					}
					#endregion

					int _after;
				}
				""")
			.GetRoot()
			.DescendantNodes()
			.OfType<FieldDeclarationSyntax>()
			.Single(x => x.Declaration.Variables[0].Identifier.Text == field);

		// Act
		RegionDirectiveTriviaSyntax? region = RegionReader.FindRegion(member);

		// Assert
		string? name = region is null ? null : RegionReader.GetName(region);

		name
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="RegionReader.GetName" />: the name of a region of several words comes without the spaces around it.
	/// </summary>
	[Test]
	public void GetName_Leaves_Out_The_Spaces_Around_The_Name()
	{
		// Arrange
		RegionDirectiveTriviaSyntax region = CSharpSyntaxTree
			.ParseText("#region  Nested Types \n#endregion")
			.GetRoot()
			.DescendantNodes(descendIntoTrivia: true)
			.OfType<RegionDirectiveTriviaSyntax>()
			.Single();

		// Act
		string name = RegionReader.GetName(region);

		// Assert
		name
			.Should()
			.Be("Nested Types");
	}
	#endregion
}
