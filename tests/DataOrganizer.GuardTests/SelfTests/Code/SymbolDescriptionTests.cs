using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="SymbolDescription" /> type.
/// </summary>
[TestFixture]
internal sealed class SymbolDescriptionTests
{
	#region Methods
	/// <summary>
	/// <see cref="SymbolDescription.Describe(ISymbol, string)" />: a type outside another type is described by its file,
	/// its line and its name alone.
	/// </summary>
	[Test]
	public void Describe_Gives_A_Type_Without_An_Owner()
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(SourceMarkup.Parse("class C { }"), filePath: "src/Sample.cs");

		INamedTypeSymbol type = compilation.GetTypeByMetadataName("C")!;

		// Act
		string description = SymbolDescription.Describe(type);

		// Assert
		description
			.Should()
			.Be("src/Sample.cs:1 C");
	}

	/// <summary>
	/// <see cref="SymbolDescription.Describe(Location, string)" />: a place is described by its file, its line counted
	/// from one and the text.
	/// </summary>
	[Test]
	public void Describe_Gives_The_File_And_The_Line_Of_A_Place()
	{
		// Arrange
		MarkedSource source = SourceMarkup.Parse(
			"""
			class C
			{
				int [|P|] => 0;
			}
			""");

		CSharpCompilation compilation = CompilationFactory.CreateCompilation(source, filePath: "src/Sample.cs");

		Location location = Location.Create(compilation.SyntaxTrees[0], source.Spans[0]);

		// Act
		string description = SymbolDescription.Describe(location, "text");

		// Assert
		description
			.Should()
			.Be("src/Sample.cs:3 text");
	}

	/// <summary>
	/// <see cref="SymbolDescription.Describe(ISymbol, string)" />: a member is described by its file, its line counted
	/// from one, its type and its own name or the given one.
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

	/// <summary>
	/// <see cref="SymbolDescription.Describe(SyntaxNeighbours)" />: two neighbours are described by the file and the line
	/// of the second, its text and the text of the first.
	/// </summary>
	[Test]
	public void Describe_Gives_The_Place_Of_The_Second_Neighbour_And_Both_Texts()
	{
		// Arrange
		BaseListSyntax list = CSharpSyntaxTree
			.ParseText(
				"""
				class C :
					IB,
					IA;
				""",
				path: "src/Sample.cs")
			.GetRoot()
			.DescendantNodes()
			.OfType<BaseListSyntax>()
			.Single();

		SyntaxNeighbours neighbours = SourceSyntax
			.EnumerateNeighbours(list.Types)
			.Single();

		// Act
		string description = SymbolDescription.Describe(neighbours);

		// Assert
		description
			.Should()
			.Be("src/Sample.cs:3 IA stands below IB");
	}
	#endregion
}
