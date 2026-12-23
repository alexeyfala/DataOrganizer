using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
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
	#region Data
	/// <summary>
	/// The most items a list keeps on the line of its opening parenthesis.
	/// </summary>
	private const int MostItemsOnOneLine = 2;
	#endregion

	#region Methods
	/// <summary>
	/// A constructor call of a declaration, <c>: base(…)</c>, <c>: this(…)</c> or the base type of a positional record,
	/// starts on the line of the closing parenthesis of the parameters.
	/// </summary>
	[Test]
	public void Constructor_Calls_Follow_The_Parameters()
	{
		// Act
		SyntaxNode[] calls = [.. EnumerateNodes().Where(IsConstructorCall)];

		string[] detached =
		[
			.. calls
				.Where(IsDetached)
				.Select(static x => Describe(x, GetColon(x).SpanStart))
		];

		// Assert
		calls
			.Should()
			.NotBeEmpty();

		detached
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A list of more than two items, or with an item of several lines, puts each item on a line of its own: the first on
	/// the line after the opening parenthesis, each one tab deeper than the line of that parenthesis.
	/// </summary>
	[Test]
	public void Long_Lists_Stand_One_Item_Per_Line()
	{
		// Act
		SyntaxNode[] lists = [.. EnumerateLists()];

		string[] misplaced =
		[
			.. lists
				.Where(static x => IsLong(x) && HasMisplacedItem(x))
				.Select(static x => Describe(x, x.SpanStart))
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
	/// A list of one or two items, each of one line, stands on the line of its opening parenthesis, the closing one
	/// included.
	/// </summary>
	[Test]
	public void Short_Lists_Stand_On_One_Line()
	{
		// Act
		SyntaxNode[] lists = [.. EnumerateLists()];

		string[] spread =
		[
			.. lists
				.Where(static x => !IsLong(x) && SpansLines(x))
				.Select(static x => Describe(x, x.SpanStart))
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
	/// Describes a place by its file, its line and the text of that line.
	/// </summary>
	private static string Describe(SyntaxNode node, int position)
	{
		int line = SourceSyntax.GetLine(node, position);

		return $"{node.SyntaxTree.FilePath}:{line + 1} {ReadLine(node, line).Trim()}";
	}

	/// <summary>
	/// Enumerates the lists the guard lays out: the parameters of every declaration but a lambda or an anonymous method,
	/// and the arguments of every constructor call of a declaration.
	/// </summary>
	private static IEnumerable<SyntaxNode> EnumerateLists() => EnumerateNodes().Where(IsGuardedList);

	/// <summary>
	/// Enumerates every node of the syntax trees of the code.
	/// </summary>
	private static IEnumerable<SyntaxNode> EnumerateNodes()
	{
		return SourceSyntax
			.GetTrees()
			.SelectMany(static x => x.GetRoot().DescendantNodes());
	}

	/// <summary>
	/// Gets the colon in front of a constructor call: its own one for <c>: base(…)</c> and <c>: this(…)</c>, the one of
	/// the base list for the base type of a record, which comes first in that list.
	/// </summary>
	private static SyntaxToken GetColon(SyntaxNode call)
	{
		if (call is ConstructorInitializerSyntax initializer)
		{
			return initializer.ColonToken;
		}

		return call
			.GetFirstToken()
			.GetPreviousToken();
	}

	/// <summary>
	/// Gets the whitespace that a line of the file of a node starts with.
	/// </summary>
	private static string GetIndent(SyntaxNode node, int line)
	{
		string text = ReadLine(node, line);

		return text[..(text.Length - text.TrimStart().Length)];
	}

	/// <summary>
	/// Tells whether an item of a long list starts on the line where the opening parenthesis or the item before it ends,
	/// or stands at another depth than one tab deeper than the line of the opening parenthesis.
	/// </summary>
	private static bool HasMisplacedItem(SyntaxNode list)
	{
		int previousEnd = SourceSyntax.GetLine(list, list.SpanStart);

		string indent = $"{GetIndent(list, previousEnd)}\t";

		foreach (SyntaxNode item in list.ChildNodes())
		{
			int start = SourceSyntax.GetLine(item, item.SpanStart);

			if (start <= previousEnd || GetIndent(item, start) != indent)
			{
				return true;
			}

			previousEnd = SourceSyntax.GetLine(item, item.Span.End);
		}

		return false;
	}

	/// <summary>
	/// Tells whether a node is a constructor call of a declaration: <c>: base(…)</c>, <c>: this(…)</c> or the base type
	/// of a positional record with its arguments.
	/// </summary>
	private static bool IsConstructorCall(SyntaxNode? node) => node is ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax;

	/// <summary>
	/// Tells whether the colon in front of a constructor call stands on another line than the closing parenthesis of the
	/// parameters, the token before it.
	/// </summary>
	private static bool IsDetached(SyntaxNode call)
	{
		SyntaxToken colon = GetColon(call);

		return SourceSyntax.GetLine(call, colon.SpanStart) != SourceSyntax.GetLine(call, colon.GetPreviousToken().SpanStart);
	}

	/// <summary>
	/// Tells whether a node is a list the guard lays out.
	/// </summary>
	private static bool IsGuardedList(SyntaxNode node) => node switch
	{
		ArgumentListSyntax x => IsConstructorCall(x.Parent),
		BaseParameterListSyntax x => x.Parent is not AnonymousFunctionExpressionSyntax,
		_ => false
	};

	/// <summary>
	/// Tells whether a list puts each item on a line of its own: it has more items than <see cref="MostItemsOnOneLine" />,
	/// or an item of several lines.
	/// </summary>
	private static bool IsLong(SyntaxNode list)
	{
		SyntaxNode[] items = [.. list.ChildNodes()];

		return items.Length > MostItemsOnOneLine || items.Any(SpansLines);
	}

	/// <summary>
	/// Reads a line of the file of a node, without its line end.
	/// </summary>
	private static string ReadLine(SyntaxNode node, int line)
	{
		return node
			.SyntaxTree
			.GetText()
			.Lines[line]
			.ToString();
	}

	/// <summary>
	/// Tells whether a node ends on another line than it starts.
	/// </summary>
	private static bool SpansLines(SyntaxNode node) => SourceSyntax.GetLine(node, node.SpanStart) != SourceSyntax.GetLine(node, node.Span.End);
	#endregion
}
