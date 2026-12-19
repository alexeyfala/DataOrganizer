using AwesomeAssertions;
using DataOrganizer.TestSupport.Guards;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.Tooling;

/// <summary>
/// Guards that each Debug recipe of the publishing guide repeats its Release recipe.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class PublishRecipeConsistencyTests
{
	#region Data
	/// <summary>
	/// Line that opens or closes a block of code in Markdown.
	/// </summary>
	private const string CodeFence = "```";

	/// <summary>
	/// Configuration of a Debug recipe, as its heading and its commands name it.
	/// </summary>
	private const string Debug = "Debug";

	/// <summary>
	/// The publishing guide, relative to the repository root.
	/// </summary>
	private const string GuidePath = "docs/Publishing/Publish.md";

	/// <summary>
	/// Start of the heading of a platform section, such as "## macOS".
	/// </summary>
	private const string PlatformHeading = "## ";

	/// <summary>
	/// Configuration of a Release recipe, as its heading and its commands name it.
	/// </summary>
	private const string Release = "Release";

	/// <summary>
	/// Markdown rule between the platforms of the guide.
	/// </summary>
	private const string RuleLine = "---";
	#endregion

	#region Methods
	/// <summary>
	/// The Debug recipe is its Release recipe with Debug in place of Release.
	/// </summary>
	[TestCaseSource(nameof(ReadReleaseRecipeNames))]
	public void Debug_Recipe_Repeats_Release_Recipe(string recipe)
	{
		// Arrange
		string release = ReadRecipes(Release)[recipe];

		string expected = release.Replace(Release, Debug, StringComparison.Ordinal);

		// Act
		string? actual = ReadRecipes(Debug).GetValueOrDefault(recipe);

		// Assert
		actual
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// The guide has Release recipes, and the Debug recipes bear the same names, so no recipe lacks its twin.
	/// </summary>
	[Test]
	public void Release_And_Debug_Recipes_Come_In_Pairs()
	{
		// Arrange
		string[] expected = ReadReleaseRecipeNames();

		// Act
		string[] names = [.. ReadRecipes(Debug).Keys];

		// Assert
		names
			.Should()
			.NotBeEmpty()
			.And
			.BeEquivalentTo(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the recipes of one configuration, keyed by platform and name, such as "macOS / `.dmg`".
	/// </summary>
	private static Dictionary<string, string> ReadRecipes(string configuration)
	{
		Dictionary<string, string> recipes = [];

		string platform = string.Empty;

		foreach ((string heading, string text) in ReadSections())
		{
			if (heading.StartsWith(PlatformHeading, StringComparison.Ordinal))
			{
				platform = heading[PlatformHeading.Length..];

				continue;
			}

			Match match = RecipeHeadingRegex().Match(heading);

			if (match.Success && match.Groups["configuration"].Value == configuration)
			{
				recipes.Add($"{platform} / {match.Groups["name"].Value}", text);
			}
		}

		return recipes;
	}

	/// <summary>
	/// Reads the names of the Release recipes, the cases of the Debug recipes to check.
	/// </summary>
	private static string[] ReadReleaseRecipeNames()
	{
		return [.. ReadRecipes(Release).Keys];
	}

	/// <summary>
	/// Splits the guide at its headings and rules outside blocks of code; each part has its trimmed lines after the heading.
	/// </summary>
	private static IEnumerable<GuideSection> ReadSections()
	{
		string heading = string.Empty;

		List<string> lines = [];

		bool inCode = false;

		foreach (string line in RepositoryFiles.ReadLines(GuidePath))
		{
			if (!inCode && (line.StartsWith('#', StringComparison.Ordinal) || line == RuleLine))
			{
				yield return new(heading, string.Join('\n', lines).Trim());

				heading = line;

				lines = [];

				continue;
			}

			if (line.StartsWith(CodeFence, StringComparison.Ordinal))
			{
				inCode = !inCode;
			}

			lines.Add(line);
		}

		yield return new(heading, string.Join('\n', lines).Trim());
	}

	/// <summary>
	/// Matches the heading of a recipe, such as "### `.dmg` — Release".
	/// </summary>
	[GeneratedRegex(@"^### (?<name>.+) — (?<configuration>Release|Debug)$")]
	private static partial Regex RecipeHeadingRegex();
	#endregion

	#region Nested Types
	/// <summary>
	/// A part of the guide under one heading or rule.
	/// </summary>
	/// <param name="Heading">Line of the heading or of the rule; empty for the part before the first one.</param>
	/// <param name="Text">Trimmed lines of the part after the heading.</param>
	private sealed record GuideSection(string Heading, string Text);
	#endregion
}
