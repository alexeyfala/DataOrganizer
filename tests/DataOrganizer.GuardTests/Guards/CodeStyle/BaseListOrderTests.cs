using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.TestStyle;
using DataOrganizer.TestSupport.Guards.Attributes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the order of the interfaces in the declaration of a type: the one the Sort Lines command of Visual Studio
/// gives, <see cref="VisualStudioLineOrder" />.
/// </summary>
[Guard]
[TestFixture]
internal sealed class BaseListOrderTests
{
	#region Methods
	/// <summary>
	/// The interfaces of a type follow the order of Visual Studio; the base class, which the language puts first, takes
	/// no part in it.
	/// </summary>
	[Test]
	public void Interfaces_Follow_The_Order_Of_Visual_Studio()
	{
		// Act
		SyntaxNeighbours[] neighbours = [.. EnumerateInterfaces()];

		string[] misplaced =
		[
			.. neighbours
				.Where(VisualStudioLineOrder.IsMisplaced)
				.Select(SymbolDescription.Describe)
		];

		// Assert
		neighbours
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Enumerates every pair of neighbouring interfaces in the lists of base types.
	/// </summary>
	private static IEnumerable<SyntaxNeighbours> EnumerateInterfaces()
	{
		return SourceSyntax
			.EnumerateNodes<BaseListSyntax>()
			.SelectMany(static x => SourceSyntax.EnumerateNeighbours([.. x.Types.SkipWhile(IsBaseClass)]));
	}

	/// <summary>
	/// Tells whether a base type is a class by its name.
	/// </summary>
	private static bool IsBaseClass(BaseTypeSyntax type) => !KnownTypes.IsInterfaceName(type.ToString());
	#endregion
}
