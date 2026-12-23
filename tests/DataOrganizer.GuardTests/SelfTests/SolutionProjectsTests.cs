using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;

namespace DataOrganizer.GuardTests.SelfTests;

/// <summary>
/// Tests of <see cref="SolutionProjects" /> type.
/// </summary>
[TestFixture]
internal sealed class SolutionProjectsTests
{
	#region Methods
	/// <summary>
	/// <see cref="SolutionProjects.GetName" />: a file of the source or the tests folder belongs to the project whose
	/// folder holds it, however deep.
	/// </summary>
	[TestCase("src/DataOrganizer.Shared/Extensions/StringExtensions.cs", "DataOrganizer.Shared")]
	[TestCase("tests/DataOrganizer.GuardTests/SelfTests/Code/CodeTextTests.cs", "DataOrganizer.GuardTests")]
	public void GetName_Gives_The_Project_Whose_Folder_Holds_The_File(string filePath, string expected)
	{
		// Act
		string result = SolutionProjects.GetName(filePath);

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion
}
