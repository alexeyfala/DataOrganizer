using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Markdig;
using Markdig.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that the documents tag a block of commands with <c>shell</c> when it runs in any terminal: when it holds
/// <c>dotnet</c> commands alone.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class RecipeBlockTagTests
{
	#region Data
	/// <summary>
	/// Tag of the blocks that run in any terminal.
	/// </summary>
	private const string ShellTag = "shell";
	#endregion

	#region Methods
	/// <summary>
	/// Every block of <c>dotnet</c> commands alone has the shell tag, so none is made by indentation, which takes no tag.
	/// </summary>
	[Test]
	public void Blocks_Of_Dotnet_Commands_Have_The_Shell_Tag()
	{
		// Act
		string[] violations = [.. FindBlocks(static x => HoldsOnlyDotnetCommands(x) && !HasShellTag(x))];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// The documents have blocks with the shell tag, and each holds <c>dotnet</c> commands alone.
	/// </summary>
	[Test]
	public void Shell_Blocks_Hold_Only_Dotnet_Commands()
	{
		// Arrange
		string[] blocks = [.. FindBlocks(HasShellTag)];

		// Act
		string[] violations = [.. FindBlocks(static x => HasShellTag(x) && !HoldsOnlyDotnetCommands(x))];

		// Assert
		blocks
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// No block with the shell tag has a backslash, which only Windows reads as a separator of a path.
	/// </summary>
	[Test]
	public void Shell_Blocks_Write_Paths_With_Forward_Slashes()
	{
		// Act
		string[] violations = [.. FindBlocks(static x => HasShellTag(x) && ReadLines(x).Any(static line => line.Contains('\\', StringComparison.Ordinal)))];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a line that starts with <c>dotnet</c> and has no syntax of a shell: a variable, a semicolon that ends
	/// a word, or another operator as a word of its own.
	/// </summary>
	[GeneratedRegex(@"^dotnet\s(?!.*\$)(?!.*;(?:\s|$))(?!(?:.*\s)?(?:\|\|?|&&|>>?)(?:\s|$))")]
	private static partial Regex DotnetCommandRegex();

	/// <summary>
	/// Names the place of each block of code of the documents that matches the predicate, as a path and a line number.
	/// </summary>
	private static IEnumerable<string> FindBlocks(Func<CodeBlock, bool> predicate)
	{
		return RepositoryFiles
			.EnumerateRepositoryFiles("*.md")
			.SelectMany(file => Markdown
				.Parse(file.Text)
				.Descendants<CodeBlock>()
				.Where(predicate)
				.Select(x => $"{file.FilePath}:{x.Line + 1}"));
	}

	/// <summary>
	/// Tells whether the block has the shell tag.
	/// </summary>
	private static bool HasShellTag(CodeBlock block) => block is FencedCodeBlock { Info: ShellTag };

	/// <summary>
	/// Tells whether the block has lines and each of them is a <c>dotnet</c> command.
	/// </summary>
	private static bool HoldsOnlyDotnetCommands(CodeBlock block)
	{
		string[] lines = ReadLines(block);

		return lines.Length > 0 && lines.All(DotnetCommandRegex().IsMatch);
	}

	/// <summary>
	/// Reads the trimmed lines of the block, the blank ones left out.
	/// </summary>
	private static string[] ReadLines(CodeBlock block)
	{
		return block
			.Lines
			.ToString()
			.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}
	#endregion
}
