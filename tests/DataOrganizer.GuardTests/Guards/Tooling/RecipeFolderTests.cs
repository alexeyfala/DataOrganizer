using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using Markdig;
using Markdig.Syntax;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that the commands of the documents run in the root of the repository.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class RecipeFolderTests
{
	#region Methods
	/// <summary>
	/// No line of a block of code enters a folder of the repository or takes a path above the current folder.
	/// </summary>
	[Test]
	public void Recipes_Stay_In_Repository_Root()
	{
		// Act
		RecipeLine[] lines = [.. RepositoryFiles
			.EnumerateRepositoryFiles("*.md")
			.SelectMany(static file => Markdown
				.Parse(file.Text)
				.Descendants<CodeBlock>()
				.SelectMany(static x => x
					.Lines
					.ToString()
					.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
				.Select(x => new RecipeLine(file.FilePath, x)))];

		string[] violations = [.. lines
			.Where(static x => LeavesRootRegex().IsMatch(x.Text))
			.Select(static x => $"{x.FilePath}: {x.Text}")];

		// Assert
		lines
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0, "a recipe is pasted into a terminal in the root of the repository");
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Matches a change to a folder of the repository or to the one above, or a path above the current folder.
	/// </summary>
	[GeneratedRegex(@"^cd\s+(?:\.\.|(?:src|tests|build|docs)\b)|\.\.[\\/]")]
	private static partial Regex LeavesRootRegex();
	#endregion

	#region Nested Types
	/// <summary>
	/// A line of a block of code of a document.
	/// </summary>
	/// <param name="FilePath">Path of the document.</param>
	/// <param name="Text">Text of the line.</param>
	private sealed record RecipeLine(string FilePath, string Text);
	#endregion
}
