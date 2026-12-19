using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.CodeStyle;

/// <summary>
/// Guards the code against tuples of its own.
/// </summary>
[Guard]
[TestFixture]
internal sealed class TupleTests
{
	#region Data
	/// <summary>
	/// Names of the tuple types, which code may spell out instead of writing the syntax of a tuple.
	/// </summary>
	private static readonly string[] TupleTypeNames = ["Tuple", "ValueTuple"];
	#endregion

	#region Methods
	/// <summary>
	/// The code writes no tuple: no tuple type, no tuple literal and no tuple type by name. A named or an anonymous type
	/// holds such values; a deconstruction stays, of a tuple that a library returns too.
	/// </summary>
	[Test]
	public void Code_Has_No_Tuples()
	{
		// Act
		SyntaxTree[] trees = [.. SourceSyntax.GetTrees()];

		string[] tuples =
		[
			.. trees
				.SelectMany(static x => x.GetRoot().DescendantNodes())
				.Where(IsTuple)
				.Select(Describe)
		];

		// Assert
		trees
			.Should()
			.NotBeEmpty();

		tuples
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a tuple by its file, its line and the first line of its text.
	/// </summary>
	private static string Describe(SyntaxNode tuple)
	{
		int line = tuple
			.SyntaxTree
			.GetText()
			.Lines
			.GetLineFromPosition(tuple.SpanStart)
			.LineNumber;

		string text = tuple
			.ToString()
			.Split('\n')[0]
			.Trim();

		return $"{tuple.SyntaxTree.FilePath}:{line + 1} {text}";
	}

	/// <summary>
	/// Tells whether a tuple expression is the target of a deconstruction: the left side of an assignment or the variable
	/// of a <c>foreach</c>.
	/// </summary>
	private static bool IsDeconstructionTarget(TupleExpressionSyntax expression) => expression.Parent switch
	{
		AssignmentExpressionSyntax assignment => assignment.Left == expression,
		ForEachVariableStatementSyntax loop => loop.Variable == expression,
		_ => false
	};

	/// <summary>
	/// Tells whether a node writes a tuple: a tuple type, a tuple literal or a tuple type by name. A tuple inside another
	/// one is part of the outer one.
	/// </summary>
	private static bool IsTuple(SyntaxNode node) => node switch
	{
		TupleTypeSyntax type => type.Parent is not TupleElementSyntax,
		TupleExpressionSyntax expression => expression.Parent?.Parent is not TupleExpressionSyntax && !IsDeconstructionTarget(expression),
		SimpleNameSyntax name => TupleTypeNames.Contains(name.Identifier.ValueText, StringComparer.Ordinal),
		_ => false
	};
	#endregion
}
