using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupExtensionParser" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupExtensionParserTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupExtensionParser.Parse" />: a literal keeps its quotes and the escaped braces that open it.
	/// </summary>
	[TestCase("{OnPlatform Default='Ctrl+C'}", "'Ctrl+C'")]
	[TestCase("{Binding StringFormat={}{0:N2}}", "{}{0:N2}")]
	public void Parse_Keeps_The_Quotes_And_The_Escaped_Braces_Of_A_Literal(string value, string expected)
	{
		// Act
		MarkupExtension? extension = MarkupExtensionParser.Parse(value);

		// Assert
		extension!.Arguments[0].Literal
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="MarkupExtensionParser.Parse" />: a markup extension in the value of a named argument is read as a nested
	/// one.
	/// </summary>
	[Test]
	public void Parse_Reads_A_Nested_Markup_Extension()
	{
		// Act
		MarkupExtension? extension = MarkupExtensionParser.Parse("{Binding A, Converter={StaticResource C}}");

		// Assert
		extension
			.Should()
			.BeEquivalentTo(new MarkupExtension(
				"Binding",
				[
					new() { Extension = null, Literal = "A", Name = null },
					new()
					{
						Extension = new MarkupExtension("StaticResource", [new() { Extension = null, Literal = "C", Name = null }]),
						Literal = null,
						Name = "Converter"
					}
				]));
	}

	/// <summary>
	/// <see cref="MarkupExtensionParser.Parse" />: positional and named arguments are read without the whitespace around
	/// their parts.
	/// </summary>
	[Test]
	public void Parse_Reads_Positional_And_Named_Arguments_Without_Whitespace()
	{
		// Act
		MarkupExtension? extension = MarkupExtensionParser.Parse("{Binding  Name ,  Mode = OneWay }");

		// Assert
		extension
			.Should()
			.BeEquivalentTo(new MarkupExtension(
				"Binding",
				[
					new() { Extension = null, Literal = "Name", Name = null },
					new() { Extension = null, Literal = "OneWay", Name = "Mode" }
				]));
	}

	/// <summary>
	/// <see cref="MarkupExtensionParser.Parse" />: a markup extension without arguments is read with its type.
	/// </summary>
	[Test]
	public void Parse_Reads_The_Type_Of_An_Extension_Without_Arguments()
	{
		// Act
		MarkupExtension? extension = MarkupExtensionParser.Parse("{x:Null}");

		// Assert
		extension
			.Should()
			.BeEquivalentTo(new MarkupExtension("x:Null", []));
	}

	/// <summary>
	/// <see cref="MarkupExtensionParser.Parse" />: a value is no markup extension when it is plain text, escapes its
	/// braces, goes on after the closing brace, puts a positional argument after a named one, misses the closing brace,
	/// or has <c>=</c> in a literal.
	/// </summary>
	[TestCase("Red")]
	[TestCase("{}{0}")]
	[TestCase("{Binding A} tail")]
	[TestCase("{Binding Mode=OneWay, A}")]
	[TestCase("{Binding A")]
	[TestCase("{Binding A=b=c}")]
	public void Parse_Returns_Null_For_A_Value_That_Is_No_Markup_Extension(string value)
	{
		// Act
		MarkupExtension? extension = MarkupExtensionParser.Parse(value);

		// Assert
		extension
			.Should()
			.BeNull();
	}
	#endregion
}
