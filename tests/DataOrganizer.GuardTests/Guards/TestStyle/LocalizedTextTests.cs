using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.TestStyle;

/// <summary>
/// Guards the tests against reading the localized texts, which the test style rules out.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class LocalizedTextTests
{
	#region Methods
	/// <summary>
	/// No test reads a localized text: a test checks what the code did, not what it says.
	/// </summary>
	[Test]
	public void Tests_Do_Not_Read_Localized_Texts()
	{
		// Act
		string[] files =
		[
			.. RepositoryFiles
				.EnumerateTestCode()
				.Where(static x => LocalizedStringRegex().IsMatch(CodeText.WithoutCommentsAndLiterals(x.Text)))
				.Select(static x => x.FilePath)
		];

		// Assert
		files
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a key of the localized texts, their culture and the name of a key inside <c>nameof</c> left out.
	/// </summary>
	[GeneratedRegex(@"(?<!\bnameof\s*\(\s*(?:\w+\s*\.\s*)*)\bStrings\s*\.\s*(?!Culture\b)[A-Z]\w*")]
	private static partial Regex LocalizedStringRegex();
	#endregion
}
