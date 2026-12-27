using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that .gitattributes checks the files out with the line endings .editorconfig writes them with.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class LineEndingConsistencyTests
{
	#region Methods
	/// <summary>
	/// The file patterns .gitattributes sets a line ending for, with their line endings, are those of the .editorconfig
	/// sections that set end_of_line.
	/// </summary>
	[Test]
	public void GitAttributes_Line_Endings_Match_EditorConfig()
	{
		// Arrange
		Dictionary<string, string> expected = ReadEditorConfigLineEndings();

		// Act
		Dictionary<string, string> lineEndings = GitAttributes.ReadLineEndings();

		// Assert
		lineEndings
			.Should()
			.BeEquivalentTo(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches the header of an .editorconfig section for several extensions, such as [*.{cs,csproj}].
	/// </summary>
	[GeneratedRegex(@"^\[\*\.\{(?<extensions>[\w,]+)\}\]$")]
	private static partial Regex BraceSectionRegex();

	/// <summary>
	/// Matches a line of .editorconfig that sets the line ending.
	/// </summary>
	[GeneratedRegex(@"^end_of_line\s*=\s*(?<eol>crlf|lf)$")]
	private static partial Regex EndOfLineRegex();

	/// <summary>
	/// Returns the file patterns of an .editorconfig section header: "*.cs" and "*.csproj" for [*.{cs,csproj}], "*" for [*].
	/// </summary>
	private static string[] ExpandSection(string header)
	{
		Match braces = BraceSectionRegex().Match(header);

		return braces.Success
			? [.. braces.Groups["extensions"].Value.Split(',').Select(static x => $"*.{x}")]
			: [header.Trim('[', ']')];
	}

	/// <summary>
	/// Returns the line ending of each file pattern whose .editorconfig section sets one.
	/// </summary>
	private static Dictionary<string, string> ReadEditorConfigLineEndings()
	{
		Dictionary<string, string> lineEndings = [];

		string[] patterns = [];

		foreach (string line in RepositoryFiles.ReadLines(".editorconfig"))
		{
			if (line.StartsWith('[', StringComparison.Ordinal))
			{
				patterns = ExpandSection(line);
			}
			else if (EndOfLineRegex().Match(line) is { Success: true } endOfLine)
			{
				foreach (string pattern in patterns)
				{
					lineEndings[pattern] = endOfLine.Groups["eol"].Value;
				}
			}
		}

		return lineEndings;
	}
	#endregion
}
