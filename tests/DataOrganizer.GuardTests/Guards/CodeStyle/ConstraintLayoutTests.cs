using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the layout of the constraints of a declaration, one <c>where</c> per type parameter.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ConstraintLayoutTests
{
	#region Methods
	/// <summary>
	/// A long list puts each <c>where</c> on a line of its own: the first on the line after the end of the declaration
	/// before it, each one tab deeper than the line of that end.
	/// </summary>
	[Test]
	public void Long_Lists_Stand_One_Constraint_Per_Line()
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
	/// A short list stands on the line where the declaration before it ends.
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
	/// Enumerates the lists of constraints, one per declaration that has any.
	/// </summary>
	private static IEnumerable<DeclarationList> EnumerateLists()
	{
		return SourceSyntax
			.EnumerateNodes<TypeParameterConstraintClauseSyntax>()
			.GroupBy(static x => x.Parent)
			.Select(static x => new DeclarationList
			{
				Closing = x.Last().GetLastToken(),
				Items = [.. x],
				Opening = x.First().WhereKeyword.GetPreviousToken()
			});
	}
	#endregion
}
