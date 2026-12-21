using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup.Factories;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="XamlStylerValueRules" /> type.
/// </summary>
[TestFixture]
internal sealed class XamlStylerValueRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="XamlStylerValueRules.FindUnsupportedSettings" />: a setting of values with another value than the
	/// rules follow is named with its value.
	/// </summary>
	[Test]
	public void FindUnsupportedSettings_Names_A_Setting_Of_Another_Value()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings() with
		{
			ThicknessSeparator = "Space"
		};

		// Act
		string[] unsupported = XamlStylerValueRules.FindUnsupportedSettings(settings);

		// Assert
		unsupported
			.Should()
			.Equal("Settings.XamlStyler: ThicknessSeparator = \"Space\" is not supported by the guard");
	}

	/// <summary>
	/// <see cref="XamlStylerValueRules.FindViolations" />: a value or a comment written otherwise is named with its line
	/// and what is expected there, <c>&amp;gt;</c> in place of <c>&gt;</c> included, which XAML Styler would keep.
	/// </summary>
	[TestCase("<Grid Margin=\"4 0 4 0\" />", 1, "Margin=\"4,0,4,0\"")]
	[TestCase("<Grid Tag=\"a\n\tb\" />", 1, "Tag with its value on one line")]
	[TestCase("<Style Selector=\"Grid &gt; Button\" />", 1, "Selector with > in place of &gt;")]
	[TestCase("<Grid>\n\t<!-- Note -->\n</Grid>", 2, "1 tab, then <!--  Note  -->")]
	[TestCase("<Grid>\n\t<!-- #region A -->\n</Grid>", 2, "1 tab, then <!--#region A-->")]
	[TestCase("<Grid>\n\t<!--\n\tLong\n\t-->\n</Grid>", 3, "2 tabs, then Long")]
	public void FindViolations_Names_What_XAML_Styler_Writes(
		string markup,
		int line,
		string expected)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerValueRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.Equal(new MarkupViolation(line, expected));
	}

	/// <summary>
	/// <see cref="XamlStylerValueRules.FindViolations" />: values and comments as XAML Styler writes them break no rule:
	/// a thickness with commas, <c>&gt;</c> in a selector, a padded comment, region markers and a comment on lines of
	/// its own with a blank line inside.
	/// </summary>
	[TestCase("<Grid Margin=\"4,0,4,0\" />")]
	[TestCase("<Style Selector=\"Grid > Button\" />")]
	[TestCase("<Grid>\n\t<!--  Note  -->\n\t<!--#region Brushes-->\n\t<!--#endregion-->\n\t<!--\n\t\tLong\n\t\t\n\t\tText\n\t-->\n</Grid>")]
	public void FindViolations_Passes_Values_And_Comments_Written_By_XAML_Styler(string markup)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerValueRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
