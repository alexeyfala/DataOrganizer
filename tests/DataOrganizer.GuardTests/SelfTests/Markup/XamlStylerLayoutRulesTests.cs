using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup.Factories;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="XamlStylerLayoutRules" /> type.
/// </summary>
[TestFixture]
internal sealed class XamlStylerLayoutRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="XamlStylerLayoutRules.FindUnsupportedSettings" />: a setting of the layout with another value than the
	/// rules follow is named with its value.
	/// </summary>
	[Test]
	public void FindUnsupportedSettings_Names_A_Setting_Of_Another_Value()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings() with
		{
			IndentWithTabs = false
		};

		// Act
		string[] unsupported = XamlStylerLayoutRules.FindUnsupportedSettings(settings);

		// Assert
		unsupported
			.Should()
			.Equal("Settings.XamlStyler: IndentWithTabs = false is not supported by the guard");
	}

	/// <summary>
	/// <see cref="XamlStylerLayoutRules.FindViolations" />: each place that XAML Styler lays out otherwise is named with
	/// its line and the layout it expects there.
	/// </summary>
	[TestCase("<Grid>\n  <Button />\n</Grid>", 2, "<Button> at the start of a line after 1 tab")]
	[TestCase("<Grid><Button />\n</Grid>", 1, "<Button> at the start of a line after 1 tab")]
	[TestCase("<Grid\n\tName=\"A\" Margin=\"1\" />", 2, "Margin at the start of a line after 1 tab")]
	[TestCase("<Grid\n\tName=\"A\" />", 2, "Name after one space on the line of <Grid>")]
	[TestCase("<Grid Name = \"A\" />", 1, "Name=\" with no spaces around = and the value in double quotes")]
	[TestCase("<Grid Name='A' />", 1, "Name=\" with no spaces around = and the value in double quotes")]
	[TestCase("<Grid Name=\"A\"/>", 1, "\" />\" right after Name")]
	[TestCase("<Grid Name=\"A\" >\n\t<Button />\n</Grid>", 1, "\">\" right after Name")]
	[TestCase("<Grid>\n</Grid>", 1, "<Grid /> with no end tag, as the element holds nothing")]
	[TestCase("<Brush> Red </Brush>", 1, "<Brush>, its text and </Brush> on one line, with no spaces around the text")]
	[TestCase("<Grid>\n\t<Button />\n\t</Grid>", 3, "</Grid> at the start of a line after 0 tabs")]
	[TestCase("<Grid>\n\t<Button /> \n</Grid>", 2, "the line ends with no spaces or tabs")]
	[TestCase("<Grid>\n\t\n\t<Button />\n</Grid>", 2, "the line ends with no spaces or tabs")]
	[TestCase("<TextBlock\n\tName=\"A\"\n\tMargin=\"1\">\nText\n</TextBlock>", 4, "\"Text\" at the start of a line after 1 tab")]
	[TestCase("<Grid />\n\t", 2, "the line ends with no spaces or tabs")]
	public void FindViolations_Names_The_Layout_XAML_Styler_Expects(
		string markup,
		int line,
		string expected)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerLayoutRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.Equal(new MarkupViolation(line, expected));
	}

	/// <summary>
	/// <see cref="XamlStylerLayoutRules.FindViolations" />: markup that XAML Styler leaves as it is breaks no rule, an
	/// inline element beside another, a short text beside its tags and the attributes of an exempt element included.
	/// </summary>
	[TestCase("<Grid>\n\t<Button />\n</Grid>")]
	[TestCase("<Grid\n\tName=\"A\"\n\tMargin=\"1\">\n\t<TextBlock Text=\"x\" />\n</Grid>")]
	[TestCase("<Style>\n\t<Setter Property=\"A\" Value=\"B\" />\n</Style>")]
	[TestCase("<Brush Color=\"A\">Red</Brush>")]
	[TestCase("<Grid>\n\n\t<Button />\n</Grid>")]
	[TestCase("<TextBlock>\n\t<Run Text=\"a\" /> <Run Text=\"b\" />\n</TextBlock>")]
	[TestCase("<TextBlock\n\tName=\"A\"\n\tMargin=\"1\">\n\tText\n</TextBlock>")]
	public void FindViolations_Passes_Markup_Laid_Out_By_XAML_Styler(string markup)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerLayoutRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
