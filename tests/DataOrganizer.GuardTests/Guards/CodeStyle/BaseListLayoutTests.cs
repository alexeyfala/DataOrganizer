using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the layout of the base types in the declaration of a type: its base class and its interfaces.
/// </summary>
[Guard]
[TestFixture]
internal sealed class BaseListLayoutTests
{
	#region Methods
	/// <summary>
	/// The colon in front of the base types stands on the line where the declaration before it ends.
	/// </summary>
	[Test]
	public void Colons_Follow_The_Declaration()
	{
		// Act
		SyntaxToken[] colons = [.. SourceSyntax.EnumerateNodes<BaseListSyntax>().Select(static x => x.ColonToken)];

		string[] detached =
		[
			.. colons
				.Where(ListLayout.IsDetached)
				.Select(ListLayout.Describe)
		];

		// Assert
		colons
			.Should()
			.NotBeEmpty();

		detached
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A long list puts each type on a line of its own: the first on the line after the colon, each one tab deeper than
	/// the line of the colon.
	/// </summary>
	[Test]
	public void Long_Lists_Stand_One_Type_Per_Line()
	{
		// Act
		DeclarationList[] lists = [.. EnumerateLists()];

		string[] misplaced =
		[
			.. lists
				.Where(ListLayout.HasMisplacedItem)
				.Select(static x => ListLayout.Describe(x.Opening))
		];

		// Assert
		lists
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A short list stands on the line of its colon.
	/// </summary>
	[Test]
	public void Short_Lists_Stand_On_One_Line()
	{
		// Act
		DeclarationList[] lists = [.. EnumerateLists()];

		string[] spread =
		[
			.. lists
				.Where(ListLayout.IsSpread)
				.Select(static x => ListLayout.Describe(x.Opening))
		];

		// Assert
		lists
			.Should()
			.NotBeEmpty();

		spread
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates the lists of base types. A record that passes arguments to its base type is left out: that type
	/// stands on the line of the parameters, however many lines its arguments take.
	/// </summary>
	private static IEnumerable<DeclarationList> EnumerateLists()
	{
		return SourceSyntax
			.EnumerateNodes<BaseListSyntax>()
			.Where(static x => x.Types[0] is not PrimaryConstructorBaseTypeSyntax)
			.Select(static x => new DeclarationList
			{
				Closing = x.GetLastToken(),
				Items = x.Types,
				Opening = x.ColonToken
			});
	}
	#endregion
}
