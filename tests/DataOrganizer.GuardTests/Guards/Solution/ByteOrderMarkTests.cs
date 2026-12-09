using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace DataOrganizer.GuardTests.Guards.Solution;

/// <summary>
/// Guards the byte order marks of the files of the solution: Markdown keeps one, the other files go without.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ByteOrderMarkTests
{
	#region Data
	/// <summary>
	/// Extension of the C# files, whose encoding StyleCop checks.
	/// </summary>
	private const string CodeExtension = ".cs";

	/// <summary>
	/// Extension of the Markdown files, which keep the mark so Windows tools do not guess the encoding.
	/// </summary>
	private const string MarkdownExtension = ".md";

	/// <summary>
	/// Extensions of the PowerShell scripts, which Windows PowerShell reads as UTF-8 only with the mark.
	/// </summary>
	private static readonly string[] ScriptExtensions = [".ps1", ".psd1", ".psm1"];
	#endregion

	#region Methods
	/// <summary>
	/// Every Markdown file starts with a byte order mark.
	/// </summary>
	[Test]
	public void Markdown_Files_Start_With_A_Byte_Order_Mark()
	{
		// Act
		string[] violations = [.. FindFiles(IsMarkdown, static x => !StartsWithByteOrderMark(x))];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A file that is neither code, Markdown nor a script starts without a byte order mark.
	/// </summary>
	[Test]
	public void Other_Files_Start_Without_A_Byte_Order_Mark()
	{
		// Act
		string[] violations = [.. FindFiles(static x => !IsCode(x) && !IsMarkdown(x) && !IsScript(x), StartsWithByteOrderMark)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A script starts with a byte order mark exactly when its text goes beyond ASCII.
	/// </summary>
	[Test]
	public void Scripts_Start_With_A_Byte_Order_Mark_Only_When_Their_Text_Is_Not_Ascii()
	{
		// Act
		string[] violations = [.. FindFiles(IsScript, static x => StartsWithByteOrderMark(x) == IsAsciiText(x))];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Paths of the files of the solution that the filter covers and whose contents violate the rule.
	/// </summary>
	private static IEnumerable<string> FindFiles(Func<string, bool> covers, Func<byte[], bool> violates)
	{
		string root = RepositoryFiles.LocateRoot();

		return RepositoryFiles
			.EnumerateSolutionFiles()
			.Where(covers)
			.Where(path => violates(File.ReadAllBytes(Path.Combine(root, path))));
	}

	/// <summary>
	/// Tells whether the text after the byte order mark, if any, is plain ASCII.
	/// </summary>
	private static bool IsAsciiText(byte[] contents)
	{
		int start = StartsWithByteOrderMark(contents) ? Encoding.UTF8.Preamble.Length : 0;

		return Ascii.IsValid(contents.AsSpan(start));
	}

	/// <summary>
	/// Tells whether the path is a C# file.
	/// </summary>
	private static bool IsCode(string path) => string.Equals(Path.GetExtension(path), CodeExtension, StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Tells whether the path is a Markdown file.
	/// </summary>
	private static bool IsMarkdown(string path) => string.Equals(Path.GetExtension(path), MarkdownExtension, StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// Tells whether the path is a PowerShell script.
	/// </summary>
	private static bool IsScript(string path) => ScriptExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Tells whether the contents start with the UTF-8 byte order mark.
	/// </summary>
	private static bool StartsWithByteOrderMark(byte[] contents) => contents.AsSpan().StartsWith(Encoding.UTF8.Preamble);
	#endregion
}
