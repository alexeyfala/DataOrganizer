using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="SymbolDescription" /> type.
/// </summary>
[TestFixture]
internal sealed class SymbolDescriptionTests
{
	#region Methods
	/// <summary>
	/// <see cref="SymbolDescription.Describe" />: a member is described by its file, its line counted from one, its type
	/// and its own name or the given one.
	/// </summary>
	[TestCase(null, "src/Sample.cs:3 C.P")]
	[TestCase("Q", "src/Sample.cs:3 C.Q")]
	public void Describe_Gives_The_File_The_Line_The_Type_And_The_Name(string? name, string expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse(
				"""
				class C
				{
					public int P { get; set; }
				}
				"""),
			filePath: "src/Sample.cs");

		IPropertySymbol property = CompilationFactory.GetProperty(compilation);

		// Act
		string description = SymbolDescription.Describe(property, name);

		// Assert
		description
			.Should()
			.Be(expected);
	}
	#endregion
}
