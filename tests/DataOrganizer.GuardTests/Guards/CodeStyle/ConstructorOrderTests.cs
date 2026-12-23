using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the order of the parameters of a constructor and of the assignments that store them: the one the Sort Lines
/// command of Visual Studio gives, <see cref="VisualStudioLineOrder" />.
/// </summary>
[Guard]
[TestFixture]
internal sealed class ConstructorOrderTests
{
	#region Data
	/// <summary>
	/// Attribute of a type whose constructor the compiler calls with the parameters in an order of its own.
	/// </summary>
	private const string CompilerOrderAttribute = "InterpolatedStringHandler";
	#endregion

	#region Methods
	/// <summary>
	/// Assignments of parameters that follow one another in a constructor stand in the order of Visual Studio; any other
	/// statement between them starts a new group.
	/// </summary>
	[Test]
	public void Assignments_Of_Parameters_Follow_The_Order_Of_Visual_Studio()
	{
		// Act
		SyntaxNeighbours[] neighbours = [.. EnumerateAssignments()];

		string[] misplaced =
		[
			.. neighbours
				.Where(IsMisplaced)
				.Select(Describe)
		];

		// Assert
		neighbours
			.Should()
			.NotBeEmpty();

		misplaced
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// The parameters of a constructor that stand one per line follow the order of Visual Studio; the optional ones make
	/// a group of their own, which the language puts last.
	/// </summary>
	[Test]
	public void Parameters_Follow_The_Order_Of_Visual_Studio()
	{
		// Act
		SyntaxNeighbours[] neighbours = [.. EnumerateParameters()];

		string[] misplaced =
		[
			.. neighbours
				.Where(IsMisplaced)
				.Select(Describe)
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
	/// Tells whether a statement of a constructor stores one of its parameters as it is in a member.
	/// </summary>
	private static bool AssignsParameter(SyntaxNode statement, ConstructorDeclarationSyntax constructor)
	{
		return statement is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { Left: IdentifierNameSyntax, Right: IdentifierNameSyntax value } assignment }
			&& assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
			&& constructor.ParameterList.Parameters.Any(x => x.Identifier.Text == value.Identifier.Text);
	}

	/// <summary>
	/// Describes the second of two neighbours by its place, its text and the text of the first.
	/// </summary>
	private static string Describe(SyntaxNeighbours neighbours)
	{
		return SymbolDescription.Describe(neighbours.Next.GetLocation(), $"{neighbours.Next} stands below {neighbours.Previous}");
	}

	/// <summary>
	/// Enumerates every pair of neighbouring statements of a constructor that both store a parameter.
	/// </summary>
	private static IEnumerable<SyntaxNeighbours> EnumerateAssignments()
	{
		return SourceSyntax
			.EnumerateNodes<ConstructorDeclarationSyntax>()
			.Where(static x => x.Body is not null)
			.SelectMany(static x => SourceSyntax
				.EnumerateNeighbours(x.Body!.Statements)
				.Where(pair => AssignsParameter(pair.Previous, x) && AssignsParameter(pair.Next, x)));
	}

	/// <summary>
	/// Enumerates every pair of neighbouring parameters in the long lists of the constructors, but for a pair of
	/// a required parameter and an optional one.
	/// </summary>
	private static IEnumerable<SyntaxNeighbours> EnumerateParameters()
	{
		return SourceSyntax
			.EnumerateNodes<ConstructorDeclarationSyntax>()
			.Where(static x => !AttributeReader.HasAttribute((TypeDeclarationSyntax)x.Parent!, CompilerOrderAttribute))
			.Select(static x => x.ParameterList.Parameters)
			.Where(static x => ListLayout.IsLong(x))
			.SelectMany(static x => SourceSyntax.EnumerateNeighbours(x))
			.Where(static x => IsOptional(x.Previous) == IsOptional(x.Next));
	}

	/// <summary>
	/// Tells whether Visual Studio puts the second of two neighbours above the first.
	/// </summary>
	private static bool IsMisplaced(SyntaxNeighbours neighbours)
	{
		return VisualStudioLineOrder.Compare(neighbours.Previous.ToString(), neighbours.Next.ToString()) > 0;
	}

	/// <summary>
	/// Tells whether a parameter has a default value.
	/// </summary>
	private static bool IsOptional(SyntaxNode parameter) => parameter is ParameterSyntax { Default: not null };
	#endregion
}
