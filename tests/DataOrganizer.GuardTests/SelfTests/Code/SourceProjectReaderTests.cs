using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="SourceProjectReader" /> type.
/// </summary>
[TestFixture]
internal sealed class SourceProjectReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="SourceProjectReader.FindPublicTypes" />: the public types that the files of a project declare outside
	/// other types are found with their project; internal and nested types and the files of other folders are left out.
	/// </summary>
	[Test]
	public void FindPublicTypes_Finds_The_Public_Top_Level_Types_Of_The_Projects()
	{
		// Arrange
		CSharpCompilation sample = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("public class A { public class Nested { } } internal class B { } public interface I { }"),
			filePath: "src/P/A.cs");

		// A tree of another project, parsed as the sample is.
		CSharpCompilation compilation = sample.AddSyntaxTrees(CSharpSyntaxTree.ParseText(
			"public class Other { }",
			(CSharpParseOptions)sample.SyntaxTrees[0].Options,
			"src/Q/Other.cs"));

		SourceProject project = new()
		{
			Folder = "src/P/",
			IsProgram = false,
			Name = "P"
		};

		// Act
		Dictionary<INamedTypeSymbol, SourceProject> found = SourceProjectReader.FindPublicTypes(compilation, [project]);

		// Assert
		found.Keys.Select(static x => x.Name)
			.Should()
			.BeEquivalentTo("A", "I");

		found.Values
			.Should()
			.AllBeEquivalentTo(project);
	}

	/// <summary>
	/// <see cref="SourceProjectReader.Read" />: a project file gives the folder of the files of its project, its name and
	/// whether it builds a program.
	/// </summary>
	[TestCase("<Project><PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup></Project>", true)]
	[TestCase("<Project><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>", true)]
	[TestCase("<Project><PropertyGroup><OutputType>Library</OutputType></PropertyGroup></Project>", false)]
	[TestCase("<Project />", false)]
	public void Read_Reads_The_Project_From_Its_File(string text, bool isProgram)
	{
		// Arrange
		TextFile file = new("src/P/P.csproj", text);

		// Act
		SourceProject project = SourceProjectReader.Read(file);

		// Assert
		project.Folder
			.Should()
			.Be("src/P/");

		project.IsProgram
			.Should()
			.Be(isProgram);

		project.Name
			.Should()
			.Be("P");
	}
	#endregion
}
