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
/// Guards the layout of the parameters of declarations and of the arguments of the constructor calls in them.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ParameterLayoutTests
{
	#region Methods
	/// <summary>
	/// A constructor call of a constructor, <c>: base(…)</c> or <c>: this(…)</c>, starts on the line of the closing
	/// parenthesis of the parameters.
	/// </summary>
	[Test]
	public void Constructor_Calls_Follow_The_Parameters()
	{
		// Act
		SyntaxToken[] colons = [.. SourceSyntax.EnumerateNodes<ConstructorInitializerSyntax>().Select(static x => x.ColonToken)];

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
	/// A long list puts each item on a line of its own: the first on the line after the opening parenthesis, each one
	/// tab deeper than the line of that parenthesis.
	/// </summary>
	[Test]
	public void Long_Lists_Stand_One_Item_Per_Line()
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
	/// A short list stands on the line of its opening parenthesis, the closing one included.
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
	/// Enumerates the lists the guard lays out: the parameters of every declaration but a lambda or an anonymous method,
	/// and the arguments of every constructor call of a declaration.
	/// </summary>
	private static IEnumerable<DeclarationList> EnumerateLists()
	{
		return SourceSyntax
			.EnumerateNodes<SyntaxNode>()
			.Where(IsGuardedList)
			.Select(static x => new DeclarationList
			{
				Closing = x.GetLastToken(),
				Items = [.. x.ChildNodes()],
				Opening = x.GetFirstToken()
			});
	}

	/// <summary>
	/// Tells whether a node is a list the guard lays out.
	/// </summary>
	private static bool IsGuardedList(SyntaxNode node) => node switch
	{
		ArgumentListSyntax x => x.Parent is ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax,
		BaseParameterListSyntax x => x.Parent is not AnonymousFunctionExpressionSyntax,
		_ => false
	};
	#endregion
}
