using AwesomeAssertions;
using DataOrganizer.Infrastructure.FileSystemOperations.Enums;
using DataOrganizer.Infrastructure.FileSystemOperations.Helpers;
using DataOrganizer.TestSupport.Common;

namespace DataOrganizer.Infrastructure.UnitTests.FileSystemOperations.Helpers;

/// <summary>
/// Tests of <see cref="FileNameRules" /> type.
/// </summary>
[TestFixture]
internal sealed class FileNameRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="FileNameRules.FindViolation" />: a name gets through its length in UTF-8 bytes, not in characters, up to
	/// the longest file name.
	/// </summary>
	[TestCase('n', 255, ExpectedResult = FileNameViolation.None)]
	[TestCase('n', 256, ExpectedResult = FileNameViolation.TooLong)]
	[TestCase('Ж', 127, ExpectedResult = FileNameViolation.None)]
	[TestCase('Ж', 128, ExpectedResult = FileNameViolation.TooLong)]
	public FileNameViolation FindViolation_Counts_The_Length_In_Bytes(char character, int count)
	{
		return FileNameRules.FindViolation(new string(character, count), TestPath.Root);
	}

	/// <summary>
	/// <see cref="FileNameRules.FindViolation" />: names the first rule that a name breaks.
	/// </summary>
	[TestCase("", ExpectedResult = FileNameViolation.Empty)]
	[TestCase("a:b.txt", ExpectedResult = FileNameViolation.ForbiddenChar)]
	[TestCase("a/b.txt", ExpectedResult = FileNameViolation.ForbiddenChar)]
	[TestCase(@"a\b.txt", ExpectedResult = FileNameViolation.ForbiddenChar)]
	[TestCase("tab\there.txt", ExpectedResult = FileNameViolation.ForbiddenChar)]
	[TestCase("con.txt", ExpectedResult = FileNameViolation.ReservedName)]
	[TestCase("con.", ExpectedResult = FileNameViolation.ReservedName)]
	[TestCase("CON?.", ExpectedResult = FileNameViolation.ForbiddenChar)]
	[TestCase("notes.", ExpectedResult = FileNameViolation.IgnoredTail)]
	[TestCase("notes ", ExpectedResult = FileNameViolation.IgnoredTail)]
	[TestCase("..", ExpectedResult = FileNameViolation.IgnoredTail)]
	public FileNameViolation FindViolation_Finds_The_First_Rule_A_Name_Breaks(string fileName)
	{
		return FileNameRules.FindViolation(fileName, TestPath.Root);
	}

	/// <summary>
	/// <see cref="FileNameRules.FindViolation" />: keeps a name that every file system accepts.
	/// </summary>
	[TestCase("notes.txt")]
	[TestCase(".txt")]
	[TestCase(" notes.txt")]
	[TestCase("Привет 👋.txt")]
	[TestCase("CONSOLE.txt")]
	[TestCase("COM10.log")]
	public void FindViolation_Keeps_A_Name_Every_File_System_Accepts(string fileName)
	{
		// Act, Assert
		FileNameRules
			.FindViolation(fileName, TestPath.Root)
			.Should()
			.Be(FileNameViolation.None);
	}

	/// <summary>
	/// <see cref="FileNameRules.FindViolation" />: a full path of the file gets through up to the longest path that every
	/// program of Windows opens.
	/// </summary>
	[TestCase(0, ExpectedResult = FileNameViolation.None)]
	[TestCase(1, ExpectedResult = FileNameViolation.PathTooLong)]
	public FileNameViolation FindViolation_Limits_The_Length_Of_The_Path(int extraLength)
	{
		// Arrange
		string directoryPath = TestPath.Combine(new string('d', 200));

		// The separator between the directory and the name takes one character of the path.
		int fileNameLength = FileNameRules.MaxPathLength - directoryPath.Length - 1 + extraLength;

		// Act
		return FileNameRules.FindViolation(new string('n', fileNameLength), directoryPath);
	}

	/// <summary>
	/// <see cref="FileNameRules.IsReserved" />: a device name counts alone, before an extension and before the tail
	/// Windows drops, in any case; a longer name that only starts with one does not.
	/// </summary>
	[TestCase("CON", ExpectedResult = true)]
	[TestCase("con.txt", ExpectedResult = true)]
	[TestCase("nul.tar.gz", ExpectedResult = true)]
	[TestCase("AUX .txt", ExpectedResult = true)]
	[TestCase("PRN.", ExpectedResult = true)]
	[TestCase("COM¹.txt", ExpectedResult = true)]
	[TestCase("LPT9", ExpectedResult = true)]
	[TestCase("CONSOLE.txt", ExpectedResult = false)]
	[TestCase("COM10.log", ExpectedResult = false)]
	[TestCase(".con", ExpectedResult = false)]
	public bool IsReserved_Recognizes_The_Name_Of_A_Device(string fileName)
	{
		return FileNameRules.IsReserved(fileName);
	}
	#endregion
}
