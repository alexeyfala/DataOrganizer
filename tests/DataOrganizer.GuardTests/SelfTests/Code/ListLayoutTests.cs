using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="ListLayout" /> type.
/// </summary>
[TestFixture]
internal sealed class ListLayoutTests
{
	#region Methods
	/// <summary>
	/// <see cref="ListLayout.Describe" />: a token is described by its file, its line counted from one and the text of
	/// the line without its indent.
	/// </summary>
	[Test]
	public void Describe_Gives_The_File_The_Line_And_Its_Text()
	{
		// Arrange
		SyntaxToken token = GetInitializerColon("class C\n{\n\tC() : base() { }\n}");

		// Act
		string description = ListLayout.Describe(token);

		// Assert
		description
			.Should()
			.Be("src/Sample.cs:3 C() : base() { }");
	}

	/// <summary>
	/// <see cref="ListLayout.HasMisplacedItem" />: each item of a long list, one of three items or with an item of several
	/// lines, stands on a line of its own one tab deeper than the line of the opening token; a short list has no such rule.
	/// </summary>
	[TestCase("void M(\n\tint a,\n\tint b,\n\tint c) { }", false)]
	[TestCase("\tvoid M(\n\t\tint a,\n\t\tint b,\n\t\tint c) { }", false)]
	[TestCase("void M(\n\t[A(\n\t\t1)] int a) { }", false)]
	[TestCase("void M(int a,\n\tint b) { }", false)]
	[TestCase("void M(int a, int b, int c) { }", true)]
	[TestCase("void M(int a,\n\tint b,\n\tint c) { }", true)]
	[TestCase("void M(\n\tint a, int b,\n\tint c) { }", true)]
	[TestCase("void M(\n\t\tint a,\n\t\tint b,\n\t\tint c) { }", true)]
	[TestCase("void M([A(\n\t1)] int a) { }", true)]
	[TestCase("void M(\n\t[A(\n\t)] int a, int b) { }", true)]
	public void HasMisplacedItem_Finds_An_Item_Of_A_Long_List_Out_Of_Its_Place(string code, bool expected)
	{
		// Act
		bool result = ListLayout.HasMisplacedItem(CreateList(code));

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ListLayout.HasMisplacedItem" />: a list of constraints is long from the second one on.
	/// </summary>
	[TestCase("void M<T, U>()\n\twhere T : class\n\twhere U : class { }", false)]
	[TestCase("void M<T, U>() where T : class where U : class { }", true)]
	public void HasMisplacedItem_Finds_One_Of_Two_Constraints_Out_Of_Its_Place(string code, bool expected)
	{
		// Act
		bool result = ListLayout.HasMisplacedItem(CreateConstraintList(code));

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ListLayout.IsDetached" />: a token is detached when the token before it stands on another line.
	/// </summary>
	[TestCase("class C { C() : base() { } }", false)]
	[TestCase("class C { C()\n\t: base() { } }", true)]
	public void IsDetached_Compares_The_Line_With_The_Token_Before(string code, bool expected)
	{
		// Act
		bool result = ListLayout.IsDetached(GetInitializerColon(code));

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ListLayout.IsLong" />: three items make a long list, and so does an item of several lines; the lines
	/// the items stand on do not matter.
	/// </summary>
	[TestCase("void M(int a,\n\tint b) { }", false)]
	[TestCase("void M(int a, int b, int c) { }", true)]
	[TestCase("void M([A(\n\t1)] int a) { }", true)]
	public void IsLong_Counts_The_Items_And_Their_Lines(string code, bool expected)
	{
		// Act
		bool result = ListLayout.IsLong(CreateList(code).Items);

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ListLayout.IsSpread" />: a short list, one of up to two items of one line each, is spread when it does
	/// not end on the line it starts on; a long list never is.
	/// </summary>
	[TestCase("void M(int a, int b) { }", false)]
	[TestCase("void M(\n\tint a,\n\tint b,\n\tint c) { }", false)]
	[TestCase("void M(\n\tint a) { }", true)]
	[TestCase("void M(int a,\n\tint b) { }", true)]
	[TestCase("void M(int a, int b\n) { }", true)]
	public void IsSpread_Finds_A_Short_List_Of_Several_Lines(string code, bool expected)
	{
		// Act
		bool result = ListLayout.IsSpread(CreateList(code));

		// Assert
		result
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="ListLayout.IsSpread" />: a single constraint is a short list, spread when it stands below the
	/// declaration.
	/// </summary>
	[TestCase("void M<T>() where T : class { }", false)]
	[TestCase("void M<T>()\n\twhere T : class { }", true)]
	public void IsSpread_Finds_A_Single_Constraint_On_A_Line_Of_Its_Own(string code, bool expected)
	{
		// Act
		bool result = ListLayout.IsSpread(CreateConstraintList(code));

		// Assert
		result
			.Should()
			.Be(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the list of the constraints of the only method of a sample.
	/// </summary>
	private static DeclarationList CreateConstraintList(string code)
	{
		TypeParameterConstraintClauseSyntax[] constraints =
		[
			.. Parse(code)
				.DescendantNodes()
				.OfType<TypeParameterConstraintClauseSyntax>()
		];

		return new()
		{
			Closing = constraints[^1].GetLastToken(),
			Items = constraints,
			Opening = constraints[0].WhereKeyword.GetPreviousToken()
		};
	}

	/// <summary>
	/// Creates the list of the parameters of the only method of a sample.
	/// </summary>
	private static DeclarationList CreateList(string code)
	{
		ParameterListSyntax parameters = Parse(code)
			.DescendantNodes()
			.OfType<ParameterListSyntax>()
			.Single();

		return new()
		{
			Closing = parameters.CloseParenToken,
			Items = parameters.Parameters,
			Opening = parameters.OpenParenToken
		};
	}

	/// <summary>
	/// Gets the colon of the only constructor initializer of a sample.
	/// </summary>
	private static SyntaxToken GetInitializerColon(string code)
	{
		return Parse(code)
			.DescendantNodes()
			.OfType<ConstructorInitializerSyntax>()
			.Single()
			.ColonToken;
	}

	/// <summary>
	/// Parses a sample as the file <c>src/Sample.cs</c>.
	/// </summary>
	private static SyntaxNode Parse(string code)
	{
		return CSharpSyntaxTree
			.ParseText(code, path: "src/Sample.cs")
			.GetRoot();
	}
	#endregion
}
