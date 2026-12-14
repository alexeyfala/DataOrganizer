using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the layout of the statements of a block: the blank line between them.
/// </summary>
[Guard]
[TestFixture]
internal sealed class StatementLayoutTests
{
	#region Methods
	/// <summary>
	/// Neighbouring statements of a block or of a switch section have a blank line between them. Calls of one method on
	/// one receiver may touch as a list, and the break that closes a switch section may touch the statement above it.
	/// </summary>
	[Test]
	public void Statements_Stand_Apart_By_A_Blank_Line()
	{
		// Act
		SyntaxNeighbours[] neighbours = [.. EnumerateNeighbours()];

		string[] touching =
		[
			.. neighbours
				.Where(IsTouching)
				.Select(static x => $"{Describe(x.Next)} touches the statement above")
		];

		// Assert
		neighbours
			.Should()
			.NotBeEmpty();

		touching
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a statement by its file and its line.
	/// </summary>
	private static string Describe(SyntaxNode statement) => $"{statement.SyntaxTree.FilePath}:{GetLine(statement, statement.SpanStart) + 1}";

	/// <summary>
	/// Enumerates every pair of neighbouring statements of a block or of a switch section.
	/// </summary>
	private static IEnumerable<SyntaxNeighbours> EnumerateNeighbours()
	{
		IEnumerable<SyntaxList<StatementSyntax>> lists = SourceSyntax
			.GetTrees()
			.SelectMany(static x => x.GetRoot().DescendantNodes())
			.Select(static x => x switch
			{
				BlockSyntax block => block.Statements,
				SwitchSectionSyntax section => section.Statements,
				_ => default
			});

		foreach (SyntaxList<StatementSyntax> statements in lists)
		{
			for (int i = 1; i < statements.Count; i++)
			{
				yield return new()
				{
					Next = statements[i],
					Previous = statements[i - 1]
				};
			}
		}
	}

	/// <summary>
	/// Gets the receiver and the method of a statement that is one call, as <c>services.AddTransient</c>; <c>null</c> for
	/// any other statement.
	/// </summary>
	private static string? GetCall(SyntaxNode statement)
	{
		return statement is ExpressionStatementSyntax { Expression: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } }
			? $"{access.Expression}.{access.Name.Identifier.Text}"
			: null;
	}

	/// <summary>
	/// Gets the zero-based line of a position in the file of a statement.
	/// </summary>
	private static int GetLine(SyntaxNode statement, int position)
	{
		return statement
			.SyntaxTree
			.GetText()
			.Lines
			.GetLineFromPosition(position)
			.LineNumber;
	}

	/// <summary>
	/// Tells whether a blank line stands anywhere between the end of one statement and the start of the next, a comment
	/// or a directive between them left aside.
	/// </summary>
	private static bool HasBlankLineBetween(SyntaxNeighbours neighbours)
	{
		TextLineCollection lines = neighbours
			.Next
			.SyntaxTree
			.GetText()
			.Lines;

		int first = GetLine(neighbours.Previous, neighbours.Previous.GetLastToken().Span.End) + 1;

		int next = GetLine(neighbours.Next, neighbours.Next.SpanStart);

		// Two statements on one line have no line between them.
		return Enumerable
			.Range(first, Math.Max(0, next - first))
			.Any(x => string.IsNullOrWhiteSpace(lines[x].ToString()));
	}

	/// <summary>
	/// Tells whether two neighbouring statements touch where neither a list of calls nor the break of a switch section
	/// allows it.
	/// </summary>
	private static bool IsTouching(SyntaxNeighbours neighbours)
	{
		if (HasBlankLineBetween(neighbours))
		{
			return false;
		}

		if (neighbours.Next is BreakStatementSyntax { Parent: SwitchSectionSyntax section } && section.Statements.Last() == neighbours.Next)
		{
			return false;
		}

		return GetCall(neighbours.Previous) is not { } call || call != GetCall(neighbours.Next);
	}
	#endregion
}
