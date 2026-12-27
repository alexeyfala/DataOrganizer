using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the regions that lay out the members of a type: their order and the one that holds the nested types.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class RegionLayoutTests
{
	#region Data
	/// <summary>
	/// Region that holds the types nested in a type.
	/// </summary>
	private const string NestedTypesRegion = "Nested Types";

	/// <summary>
	/// Regions that lay out the members of a type, in the order a type holds them.
	/// </summary>
	private static readonly string[] LayoutOrder =
	[
		"Properties",
		"Styled Properties",
		"Direct Properties",
		"Partial",
		"Commands",
		"Auto-Generated Commands",
		"Data",
		"Constructors",
		"Event Handlers",
		"Methods",
		"Helpers",
		NestedTypesRegion
	];
	#endregion

	#region Methods
	/// <summary>
	/// The layout regions of every type of the code, of the tests and of the programs of build follow
	/// <see cref="LayoutOrder" />; a nested type keeps an order of its own.
	/// </summary>
	[Test]
	public void Layout_Regions_Of_A_Type_Follow_One_Order()
	{
		// Act
		TextFile[] files = [.. RepositoryFiles.EnumerateRepositoryCode()];

		string[] misplaced = [.. files.SelectMany(static x => FindMisplaced(x.FilePath, x.Text))];

		// Assert
		files
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every type nested in another, an enum and a delegate included, stands in the region
	/// <see cref="NestedTypesRegion" /> of that type.
	/// </summary>
	[Test]
	public void Nested_Types_Stand_In_Their_Own_Region()
	{
		// Act
		MemberDeclarationSyntax[] types = [.. EnumerateNestedTypes()];

		string[] misplaced =
		[
			.. types
				.Where(static x => GetRegionName(x) != NestedTypesRegion)
				.Select(static x => SymbolDescription.Describe(x.GetLocation(), $"{CodeMaidMemberOrder.GetName(x)} stands in {GetRegionName(x)}"))
		];

		// Assert
		types
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates every type nested in another.
	/// </summary>
	private static IEnumerable<MemberDeclarationSyntax> EnumerateNestedTypes()
	{
		return SourceSyntax
			.EnumerateNodes<TypeDeclarationSyntax>()
			.SelectMany(static x => x.Members)
			.Where(static x => x is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax);
	}

	/// <summary>
	/// Finds the opening brace of the body of a type from the end of its name, or <c>-1</c> for a type without a body.
	/// </summary>
	private static int FindBody(string code, int start)
	{
		for (int i = start; i < code.Length; i++)
		{
			switch (code[i])
			{
				case '(' or '[':
					i = CodeText.FindClosing(code, i);
					break;
				case '{':
					return i;
				case ';':
					return -1;
			}
		}

		return -1;
	}

	/// <summary>
	/// Finds the layout regions of a file that stand below a region the order puts after them, each as its file, its
	/// type and the two regions.
	/// </summary>
	private static IEnumerable<string> FindMisplaced(string filePath, string text)
	{
		string code = CodeText.WithoutCommentsAndLiterals(text);

		TypeBody[] types =
		[
			.. TypeRegex()
				.Matches(code)
				.Select(x => new { Open = FindBody(code, x.Index + x.Length), Name = x.Groups["name"].Value })
				.Where(static x => x.Open >= 0)
				.Select(x => new TypeBody
				{
					Close = CodeText.FindClosing(code, x.Open),
					Name = x.Name,
					Open = x.Open
				})
		];

		IEnumerable<IGrouping<TypeBody, Match>> regionsByType = RegionRegex()
			.Matches(code)
			.Where(static x => LayoutOrder.Contains(x.Groups["name"].Value))
			.Select(x => new { Region = x, Owner = types.LastOrDefault(type => type.Open < x.Index && x.Index < type.Close) })
			.Where(static x => x.Owner is not null)
			.GroupBy(static x => x.Owner!, static x => x.Region);

		foreach (IGrouping<TypeBody, Match> regions in regionsByType)
		{
			string previous = string.Empty;

			foreach (string name in regions.Select(static x => x.Groups["name"].Value))
			{
				if (previous.Length > 0 && Array.IndexOf(LayoutOrder, name) < Array.IndexOf(LayoutOrder, previous))
				{
					yield return $"{filePath} {regions.Key.Name}: {name} stands below {previous}";

					continue;
				}

				previous = name;
			}
		}
	}

	/// <summary>
	/// Gets the name of the region that holds a member, or the words <c>no region</c>.
	/// </summary>
	private static string GetRegionName(MemberDeclarationSyntax member)
	{
		return RegionReader.FindRegion(member) is { } region ? RegionReader.GetName(region) : "no region";
	}

	/// <summary>
	/// Matches a region with its name.
	/// </summary>
	[GeneratedRegex(@"^[ \t]*#region[ \t]+(?<name>[^\r\n]*?)[ \t]*\r?$", RegexOptions.Multiline)]
	private static partial Regex RegionRegex();

	/// <summary>
	/// Matches the declaration of a type up to its name.
	/// </summary>
	[GeneratedRegex(@"^[ \t]*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|file|readonly|ref|unsafe|new)\s+)*(?:class|struct|interface|enum|record(?:\s+(?:class|struct))?)\s+(?<name>\w+)", RegexOptions.Multiline)]
	private static partial Regex TypeRegex();
	#endregion

	#region Nested Types
	/// <summary>
	/// A type declared in the code: its name and the braces of its body.
	/// </summary>
	private sealed record TypeBody
	{
		#region Properties
		/// <summary>
		/// Index of the closing brace of the body in the code.
		/// </summary>
		public required int Close { get; init; }

		/// <summary>
		/// Name of the type.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// Index of the opening brace of the body in the code.
		/// </summary>
		public required int Open { get; init; }
		#endregion
	}
	#endregion
}
