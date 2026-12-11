using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="CodeText" /> type.
/// </summary>
[TestFixture]
internal sealed class CodeTextTests
{
	#region Methods
	/// <summary>
	/// <see cref="CodeText.SplitStatements" />: the closing brace of a block ends its statement, the closing brace of
	/// a value, such as a hole of an interpolated string, does not.
	/// </summary>
	[TestCase("a = {x} {y} ; b();", new[] { "a = {x} {y} ;", "b();" })]
	[TestCase("return {x} {y} ;", new[] { "return {x} {y} ;" })]
	[TestCase("if (x) { y(); } b();", new[] { "if (x) { y(); }", "b();" })]
	[TestCase("if (x) { y(); } else { z(); } b();", new[] { "if (x) { y(); } else { z(); }", "b();" })]
	[TestCase("{ y(); } b();", new[] { "{ y(); }", "b();" })]
	public void SplitStatements_Ends_A_Statement_At_A_Block_Not_At_A_Value(string code, string[] expected)
	{
		// Act
		string[] statements = [.. CodeText.SplitStatements(code)];

		// Assert
		statements
			.Should()
			.Equal(expected);
	}
	#endregion
}
