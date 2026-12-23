using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests;

/// <summary>
/// Tests of <see cref="VisualStudioLineOrder" /> type.
/// </summary>
[TestFixture]
internal sealed class VisualStudioLineOrderTests
{
	#region Methods
	/// <summary>
	/// <see cref="VisualStudioLineOrder.Compare" />: lines come out in the order of Visual Studio: the case ignored, a
	/// space, a bracket and <c>_</c> before digits, digits before letters.
	/// </summary>
	[TestCase("IFoo second", "IFooBar first")]
	[TestCase("Lazy<IFoo> second", "LazyValue first")]
	[TestCase("Func<int> second", "Func2 first")]
	[TestCase("Func2 second", "FuncA first")]
	[TestCase("[Key(1)] IFoo second", "IBar first")]
	[TestCase("_second = second;", "First = first;")]
	[TestCase("string second", "TimeProvider first")]
	[TestCase("int first", "int second")]
	public void Compare_Puts_Lines_In_The_Order_Of_Visual_Studio(string first, string second)
	{
		// Arrange
		string[] lines = [second, first];

		// Act
		string[] sorted = [.. lines.Order(Comparer<string>.Create(VisualStudioLineOrder.Compare))];

		// Assert
		sorted
			.Should()
			.Equal(first, second);
	}

	/// <summary>
	/// <see cref="VisualStudioLineOrder.Compare" />: Visual Studio keeps the order of lines that differ only in case.
	/// </summary>
	[Test]
	public void Compare_Takes_Lines_That_Differ_In_Case_As_Equal()
	{
		// Act
		int result = VisualStudioLineOrder.Compare("IFoo value", "IFoo Value");

		// Assert
		result
			.Should()
			.Be(0);
	}

	/// <summary>
	/// <see cref="VisualStudioLineOrder.IsMisplaced" />: the second of two neighbours is misplaced only when Visual
	/// Studio moves it above the first.
	/// </summary>
	[TestCase("IB, IA", true)]
	[TestCase("IA, IB", false)]
	[TestCase("IA, Ia", false)]
	public void IsMisplaced_Finds_A_Neighbour_That_Belongs_Above_The_First(string types, bool expected)
	{
		// Arrange
		BaseListSyntax list = CSharpSyntaxTree
			.ParseText($"class C : {types};")
			.GetRoot()
			.DescendantNodes()
			.OfType<BaseListSyntax>()
			.Single();

		SyntaxNeighbours neighbours = SourceSyntax
			.EnumerateNeighbours(list.Types)
			.Single();

		// Act
		bool result = VisualStudioLineOrder.IsMisplaced(neighbours);

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion
}
