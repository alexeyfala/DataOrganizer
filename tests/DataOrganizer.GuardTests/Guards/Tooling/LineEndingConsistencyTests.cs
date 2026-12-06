using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that .gitattributes checks out with CRLF the files .editorconfig writes with CRLF.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class LineEndingConsistencyTests
{
	#region Methods
	/// <summary>
	/// The extensions .gitattributes marks text eol=crlf are those of the .editorconfig sections with end_of_line = crlf.
	/// </summary>
	[Test]
	public void GitAttributes_Crlf_Extensions_Match_EditorConfig()
	{
		// Arrange
		IEnumerable<string> expected = ReadEditorConfigCrlfExtensions();

		// Act
		IEnumerable<string> extensions = ReadGitAttributesCrlfExtensions();

		// Assert
		extensions
			.Should()
			.BeEquivalentTo(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a line of .gitattributes that checks the files of one extension out with CRLF.
	/// </summary>
	[GeneratedRegex(@"^\*\.(?<extension>\w+)\s+text\s+eol=crlf$")]
	private static partial Regex CrlfAttributeRegex();

	/// <summary>
	/// Matches a line of .editorconfig that sets CRLF line endings.
	/// </summary>
	[GeneratedRegex(@"^end_of_line\s*=\s*crlf$")]
	private static partial Regex CrlfEndOfLineRegex();

	/// <summary>
	/// Returns the extensions of the .editorconfig sections that set CRLF line endings.
	/// </summary>
	private static IEnumerable<string> ReadEditorConfigCrlfExtensions()
	{
		string[] section = [];

		foreach (string line in ReadLines(".editorconfig"))
		{
			if (line.StartsWith('[', StringComparison.Ordinal))
			{
				Match header = SectionRegex().Match(line);

				section = header.Success ? header.Groups["extensions"].Value.Split(',') : [];
			}
			else if (CrlfEndOfLineRegex().IsMatch(line))
			{
				foreach (string extension in section)
				{
					yield return extension;
				}
			}
		}
	}

	/// <summary>
	/// Returns the extensions whose files .gitattributes checks out with CRLF.
	/// </summary>
	private static IEnumerable<string> ReadGitAttributesCrlfExtensions()
	{
		foreach (string line in ReadLines(".gitattributes"))
		{
			Match attribute = CrlfAttributeRegex().Match(line);

			if (attribute.Success)
			{
				yield return attribute.Groups["extension"].Value;
			}
		}
	}

	/// <summary>
	/// Reads the lines of a file at the repository root, each without its line end and outer whitespace.
	/// </summary>
	private static IEnumerable<string> ReadLines(string fileName)
	{
		return RepositoryFiles
			.ReadText(fileName)
			.Split('\n')
			.Select(static x => x.Trim());
	}

	/// <summary>
	/// Matches the header of an .editorconfig section for files by extension, such as [*.cs] or [*.{cs,csproj}].
	/// </summary>
	[GeneratedRegex(@"^\[\*\.\{?(?<extensions>[\w,]+)\}?\]$")]
	private static partial Regex SectionRegex();
	#endregion
}
