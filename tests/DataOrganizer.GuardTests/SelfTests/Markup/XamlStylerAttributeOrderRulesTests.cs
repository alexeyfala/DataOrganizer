using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.GuardTests.TestHelpers.Markup.Factories;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="XamlStylerAttributeOrderRules" /> type.
/// </summary>
[TestFixture]
internal sealed class XamlStylerAttributeOrderRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="XamlStylerAttributeOrderRules.FindUnsupportedSettings" />: a setting of the order with another value
	/// than the rules follow is named with its value.
	/// </summary>
	[Test]
	public void FindUnsupportedSettings_Names_A_Setting_Of_Another_Value()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings() with
		{
			OrderAttributesByName = false
		};

		// Act
		string[] unsupported = XamlStylerAttributeOrderRules.FindUnsupportedSettings(settings);

		// Assert
		unsupported
			.Should()
			.Equal("Settings.XamlStyler: OrderAttributesByName = false is not supported by the guard");
	}

	/// <summary>
	/// <see cref="XamlStylerAttributeOrderRules.FindViolations" />: an element whose attributes stand out of order is
	/// named at its first misplaced attribute with the attribute due there: by group, by place in the group, a prefixed
	/// name before a plain one in the group of any name, then by name.
	/// </summary>
	[TestCase("<Grid\n\tMargin=\"1\"\n\tWidth=\"2\" />", 2, "Width before Margin")]
	[TestCase("<Grid\n\tHeight=\"1\"\n\tWidth=\"2\" />", 2, "Width before Height")]
	[TestCase("<Grid\n\txmlns:s=\"using:S\"\n\tBackground=\"Red\"\n\ts:Reveal.IsOn=\"True\" />", 3, "s:Reveal.IsOn before Background")]
	[TestCase("<Grid\n\tTag=\"a\"\n\tBackground=\"b\" />", 2, "Background before Tag")]
	public void FindViolations_Names_The_Attribute_Due_At_The_First_Misplaced_One(
		string markup,
		int line,
		string expected)
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerAttributeOrderRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.Equal(new MarkupViolation(line, expected));
	}

	/// <summary>
	/// <see cref="XamlStylerAttributeOrderRules.FindViolations" />: attributes in the order of XAML Styler break no rule.
	/// </summary>
	[Test]
	public void FindViolations_Passes_Attributes_In_The_Order_Of_XAML_Styler()
	{
		// Arrange
		const string markup = "<Grid\n\txmlns=\"https://github.com/avaloniaui\"\n\txmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\""
			+ "\n\txmlns:s=\"using:S\"\n\tx:Name=\"A\"\n\tGrid.Row=\"1\"\n\tWidth=\"2\"\n\tMargin=\"1\"\n\ts:Reveal.IsOn=\"True\""
			+ "\n\tBackground=\"Red\"\n\tIsVisible=\"True\" />";

		XamlStylerSettings settings = XamlStylerSettingsFactory.CreateSettings();

		// Act
		MarkupViolation[] violations = [.. XamlStylerAttributeOrderRules.FindViolations(markup, settings)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
