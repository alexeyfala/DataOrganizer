using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using Microsoft.CodeAnalysis.Text;
using System;

namespace DataOrganizer.GuardTests.SelfTests.Code;

/// <summary>
/// Tests of <see cref="SourceMarkup" /> type.
/// </summary>
[TestFixture]
internal sealed class SourceMarkupTests
{
	#region Methods
	/// <summary>
	/// <see cref="SourceMarkup.Parse" />: an error mark gives the code and the place of the error, a place marked inside it
	/// included.
	/// </summary>
	[Test]
	public void Parse_Takes_The_Code_And_The_Place_Of_An_Error()
	{
		// Act
		MarkedSource sample = SourceMarkup.Parse("x.{|CS1955:[|P|]|}()");

		// Assert
		sample.Text
			.Should()
			.Be("x.P()");

		sample.Errors
			.Should()
			.Equal(new MarkedError("CS1955", new TextSpan(2, 1)));

		sample.Spans
			.Should()
			.Equal(new TextSpan(2, 1));
	}

	/// <summary>
	/// <see cref="SourceMarkup.Parse" />: place marks are taken out of the text and give their places, nested ones too, in
	/// the order of their starts.
	/// </summary>
	[Test]
	public void Parse_Takes_The_Places_Of_The_Marks()
	{
		// Act
		MarkedSource sample = SourceMarkup.Parse("[|a[|b|]|]c[|d|]");

		// Assert
		sample.Text
			.Should()
			.Be("abcd");

		sample.Spans
			.Should()
			.Equal(new TextSpan(0, 2), new TextSpan(1, 1), new TextSpan(3, 1));

		sample.Errors
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="SourceMarkup.Parse" />: a mark without its pair, or an error mark without its code, throws.
	/// </summary>
	[TestCase("[|a")]
	[TestCase("a|]")]
	[TestCase("{|CS0103:a")]
	[TestCase("a|}")]
	[TestCase("{|CS0103a|}")]
	public void Parse_Throws_For_A_Mark_Without_Its_Pair(string markup)
	{
		// Act
		Action act = () => SourceMarkup.Parse(markup);

		// Assert
		act
			.Should()
			.ThrowExactly<ArgumentException>();
	}
	#endregion
}
