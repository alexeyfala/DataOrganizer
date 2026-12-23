using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup.Factories;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="XamlStylerMarkupExtensionRules" /> type.
/// </summary>
[TestFixture]
internal sealed class XamlStylerMarkupExtensionRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="XamlStylerMarkupExtensionRules.FindUnsupportedSettings" />: a setting of markup extensions with another
	/// value than the rules follow is named with its value.
	/// </summary>
	[Test]
	public void FindUnsupportedSettings_Names_A_Setting_Of_Another_Value()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings() with
		{
			FormatMarkupExtension = false
		};

		// Act
		string[] unsupported = XamlStylerMarkupExtensionRules.FindUnsupportedSettings(settings);

		// Assert
		unsupported
			.Should()
			.Equal("Settings.XamlStyler: FormatMarkupExtension = false is not supported by the guard");
	}

	/// <summary>
	/// <see cref="XamlStylerMarkupExtensionRules.FindViolations" />: a markup extension laid out otherwise than by
	/// XAML Styler is named at its first line that differs, with the line expected there.
	/// </summary>
	[TestCase("<Button IsEnabled=\"{OnPlatform Default=True,\n\t macOS=False}\" />", 1, "IsEnabled=\"{OnPlatform Default=True, macOS=False}\"")]
	[TestCase(
		"<Button\n\tContent=\"{TemplateBinding Foo}\"\n\tIsEnabled=\"{OnPlatform Default=True,\n\t                      macOS=False}\" />",
		4,
		"1 tab and 23 spaces, then macOS=False}\"")]
	[TestCase("<Button\n\tName=\"A\"\n\tIsEnabled=\"{OnPlatform Default=True, macOS=False}\" />", 3, "IsEnabled=\"{OnPlatform Default=True,")]
	[TestCase("<Button Content=\"{Binding A,Mode=OneWay}\" />", 1, "Content=\"{Binding A, Mode=OneWay}\"")]
	public void FindViolations_Names_The_Line_XAML_Styler_Expects(
		string markup,
		int line,
		string expected)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerMarkupExtensionRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.Equal(new MarkupViolation(line, expected));
	}

	/// <summary>
	/// <see cref="XamlStylerMarkupExtensionRules.FindViolations" />: markup extensions laid out by XAML Styler break no
	/// rule: on one line in an element of one attribute, aligned in a broken element, a binding on one line in either.
	/// </summary>
	[TestCase("<Button Content=\"{TemplateBinding Foo, Converter={StaticResource C}}\" />")]
	[TestCase("<Button\n\tContent=\"{TemplateBinding Foo}\"\n\tIsEnabled=\"{OnPlatform Default=True,\n\t                       macOS=False}\" />")]
	[TestCase("<Button\n\tName=\"A\"\n\tContent=\"{Binding A, Mode=OneWay}\" />")]
	public void FindViolations_Passes_Markup_Extensions_Laid_Out_By_XAML_Styler(string markup)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerMarkupExtensionRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
