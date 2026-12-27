using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Solution;

/// <summary>
/// Guards the line endings of the text files of the solution: LF where .gitattributes asks for it, CRLF elsewhere.
/// </summary>
[Guard]
[TestFixture]
internal sealed class LineEndingTests
{
	#region Methods
	/// <summary>
	/// The files .gitattributes checks out with LF have no CR.
	/// </summary>
	[Test]
	public void Lf_Files_End_Lines_With_Lf()
	{
		// Arrange
		string[] suffixes = ReadLfSuffixes();

		// Act
		string[] violations =
		[
			.. EnumerateTextFiles()
				.Where(x => HasSuffix(x.FilePath, suffixes))
				.Select(static x => new { x.FilePath, Count = x.Content.AsSpan().Count((byte)'\r') })
				.Where(static x => x.Count > 0)
				.Select(static x => $"{x.FilePath}: {x.Count} CR")
		];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every other text file ends each line with CRLF: no LF without a CR before it, no CR without an LF after it.
	/// </summary>
	[Test]
	public void Text_Files_End_Lines_With_Crlf()
	{
		// Arrange
		string[] suffixes = ReadLfSuffixes();

		// Act
		string[] violations =
		[
			.. EnumerateTextFiles()
				.Where(x => !HasSuffix(x.FilePath, suffixes))
				.Select(static x => new { x.FilePath, Count = CountLoneLineBreaks(x.Content) })
				.Where(static x => x.Count > 0)
				.Select(static x => $"{x.FilePath}: {x.Count} line ends without CRLF")
		];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Counts the LF bytes without a CR before them and the CR bytes without an LF after them.
	/// </summary>
	private static int CountLoneLineBreaks(byte[] content)
	{
		int count = 0;

		for (int i = 0; i < content.Length; i++)
		{
			bool loneLf = content[i] == '\n' && (i == 0 || content[i - 1] != '\r');

			bool loneCr = content[i] == '\r' && (i == content.Length - 1 || content[i + 1] != '\n');

			if (loneLf || loneCr)
			{
				count++;
			}
		}

		return count;
	}

	/// <summary>
	/// Reads the text files of the solution, each paired with its repository-relative path; a file with a zero byte
	/// counts as binary.
	/// </summary>
	private static IEnumerable<BinaryFile> EnumerateTextFiles()
	{
		return RepositoryFiles
			.EnumerateSolutionFileContents()
			.Where(static x => !x.Content.AsSpan().Contains((byte)0));
	}

	/// <summary>
	/// Tells whether a path ends with one of the suffixes.
	/// </summary>
	private static bool HasSuffix(string filePath, string[] suffixes)
	{
		return suffixes.Any(x => filePath.EndsWith(x, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>
	/// Reads the name suffixes of the files .gitattributes checks out with LF: ".sh" for the pattern "*.sh".
	/// </summary>
	private static string[] ReadLfSuffixes()
	{
		return
		[
			.. GitAttributes
				.ReadLineEndings()
				.Where(static x => x.Value == "lf")
				.Select(static x => x.Key.TrimStart('*'))
		];
	}
	#endregion
}
