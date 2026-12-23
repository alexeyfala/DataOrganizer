using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Collections.Generic;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="BindingModeRules" /> type.
/// </summary>
[TestFixture]
internal sealed class BindingModeRulesTests
{
	#region Methods
	/// <summary>
	/// <see cref="BindingModeRules.FindViolations" />: a binding without the mode it needs, or with one it does not need,
	/// is named at its line.
	/// </summary>
	[TestCaseSource(nameof(WrongSamples))]
	public void FindViolations_Names_A_Binding_With_A_Missing_Or_A_Needless_Mode(
		string markup,
		int line,
		string expected)
	{
		// Act
		MarkupViolation[] violations = [.. BindingModeRules.FindViolations(markup)];

		// Assert
		violations
			.Should()
			.Equal(new MarkupViolation(line, expected));
	}

	/// <summary>
	/// <see cref="BindingModeRules.FindViolations" />: a binding to data with a mode and a binding that needs none break no
	/// rule.
	/// </summary>
	[TestCaseSource(nameof(RightSamples))]
	public void FindViolations_Passes_A_Binding_With_The_Mode_It_Needs(string markup)
	{
		// Act
		MarkupViolation[] violations = [.. BindingModeRules.FindViolations(markup)];

		// Assert
		violations
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples whose bindings state a mode only where they need it.
	/// </summary>
	private static IEnumerable<TestCaseData> RightSamples()
	{
		yield return new TestCaseData("<TextBox Text=\"{Binding Name, Mode=TwoWay}\" />")
			.SetName("{m}(data)");

		yield return new TestCaseData("<Button Command=\"{Binding SaveCommand}\" />")
			.SetName("{m}(command)");

		yield return new TestCaseData("<Expander CloseCommand=\"{Binding CloseTabCommand}\" />")
			.SetName("{m}(command of another name)");

		yield return new TestCaseData("<Button CommandParameter=\"{Binding Id}\" />")
			.SetName("{m}(parameter of a command)");

		yield return new TestCaseData("<Grid DataContext=\"{Binding #View}\" />")
			.SetName("{m}(element)");

		yield return new TestCaseData("<Popup PlacementTarget=\"{Binding $self}\" />")
			.SetName("{m}(own element)");

		yield return new TestCaseData("<Popup PlacementTarget=\"{Binding $parent[Window]}\" />")
			.SetName("{m}(parent)");

		yield return new TestCaseData("<Popup PlacementTarget=\"{Binding RelativeSource={RelativeSource AncestorType=Window}}\" />")
			.SetName("{m}(source without a path)");

		yield return new TestCaseData("<Border Background=\"{TemplateBinding Background}\" />")
			.SetName("{m}(template binding)");

		yield return new TestCaseData("<TextBox Text=\"{TemplateBinding Text, Mode=TwoWay}\" />")
			.SetName("{m}(two-way template binding)");

		yield return new TestCaseData("<Border><Border.IsVisible><MultiBinding><Binding Path=\"Shown\" Mode=\"OneWay\" /></MultiBinding></Border.IsVisible></Border>")
			.SetName("{m}(multi-binding)");
	}

	/// <summary>
	/// Samples whose binding lacks its mode or states a needless one, paired with the line and the text of the violation.
	/// </summary>
	private static IEnumerable<TestCaseData> WrongSamples()
	{
		yield return new TestCaseData("<TextBlock\n\tMargin=\"4\"\n\tText=\"{Binding Name}\" />", 3, "a mode in Binding of Text")
			.SetName("{m}(data)");

		yield return new TestCaseData("<ContentControl Content=\"{Binding}\" />", 1, "a mode in Binding of Content")
			.SetName("{m}(data without a path)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding #View.Title}\" />", 1, "a mode in Binding of Text")
			.SetName("{m}(property of an element)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Title, ElementName=View}\" />", 1, "a mode in Binding of Text")
			.SetName("{m}(property of a source)");

		yield return new TestCaseData("<Border><Border.IsVisible><MultiBinding>\n<Binding Path=\"Shown\" /></MultiBinding></Border.IsVisible></Border>", 2, "a mode in Binding of IsVisible")
			.SetName("{m}(data in a multi-binding)");

		yield return new TestCaseData("<Button Command=\"{Binding SaveCommand, Mode=OneWay}\" />", 1, "no mode in Binding of Command")
			.SetName("{m}(command)");

		yield return new TestCaseData("<Button CommandParameter=\"{Binding Id, Mode=OneWay}\" />", 1, "no mode in Binding of CommandParameter")
			.SetName("{m}(parameter of a command)");

		yield return new TestCaseData("<Grid DataContext=\"{Binding #View, Mode=OneWay}\" />", 1, "no mode in Binding of DataContext")
			.SetName("{m}(element)");

		yield return new TestCaseData("<Border Background=\"{TemplateBinding Background, Mode=OneWay}\" />", 1, "no mode in TemplateBinding of Background")
			.SetName("{m}(template binding)");

		yield return new TestCaseData("<Border><Border.IsVisible><MultiBinding Mode=\"OneWay\" /></Border.IsVisible></Border>", 1, "no mode in MultiBinding of IsVisible")
			.SetName("{m}(multi-binding)");
	}
	#endregion
}
