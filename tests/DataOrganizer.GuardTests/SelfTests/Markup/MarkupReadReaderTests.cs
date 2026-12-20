using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using System.Collections.Generic;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupReadReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupReadReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupReadReader.EnumerateNames" />: each property the markup reads is found by its name.
	/// </summary>
	[TestCaseSource(nameof(ReadSamples))]
	public void EnumerateNames_Finds_The_Properties_The_Markup_Reads(string markup, params string[] names)
	{
		// Act
		string[] found = [.. MarkupReadReader.EnumerateNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.BeEquivalentTo(names);
	}

	/// <summary>
	/// <see cref="MarkupReadReader.EnumerateNames" />: markup that reads no property gives no name.
	/// </summary>
	[TestCaseSource(nameof(NoReadSamples))]
	public void EnumerateNames_Leaves_Out_What_Reads_No_Property(string markup)
	{
		// Act
		string[] found = [.. MarkupReadReader.EnumerateNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples that read no property.
	/// </summary>
	private static IEnumerable<TestCaseData> NoReadSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"Name\" />")
			.SetName("{m}(value)");

		yield return new TestCaseData("<TextBlock Text=\"{StaticResource Name}\" />")
			.SetName("{m}(resource)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Mode=OneWay}\" />")
			.SetName("{m}(binding without a path)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding #Caption, Mode=OneWay}\" />")
			.SetName("{m}(element)");

		yield return new TestCaseData("<Style Selector=\"Border#Lines:pointerover\" />")
			.SetName("{m}(selector without a condition)");

		yield return new TestCaseData("<Setter Property=\"Margin\" Value=\"4\" />")
			.SetName("{m}(setter)");
	}

	/// <summary>
	/// Samples paired with the names of the properties they read.
	/// </summary>
	private static IEnumerable<TestCaseData> ReadSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"{Binding Name, Mode=OneWay}\" />", "Name")
			.SetName("{m}(path)");

		yield return new TestCaseData("<TextBlock Text=\"{CompiledBinding Path=Items.Count, Mode=OneTime}\" />", "Items", "Count")
			.SetName("{m}(path of members)");

		yield return new TestCaseData("<TextBlock IsVisible=\"{Binding !IsHidden, Mode=OneWay}\" />", "IsHidden")
			.SetName("{m}(negation)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding #Editor.Status.Line, Mode=OneWay}\" />", "Status", "Line")
			.SetName("{m}(element)");

		yield return new TestCaseData("<Border IsVisible=\"{Binding $parent[Button;1].IsPointerOver, Mode=OneWay}\" />", "IsPointerOver")
			.SetName("{m}(parent)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding $self.(assists:TextFieldAssist.Label), Mode=OneWay}\" />", "Label")
			.SetName("{m}(attached property)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding $parent[UserControl].((vm:EditorViewModel)DataContext).Title, Mode=OneWay}\" />", "DataContext", "Title")
			.SetName("{m}(cast)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Values[Key].Name, Mode=OneWay}\" />", "Values", "Name")
			.SetName("{m}(indexer)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Loading^, Mode=OneWay}\" />", "Loading")
			.SetName("{m}(stream)");

		yield return new TestCaseData("<TextBlock><TextBlock.Text><Binding Path=\"Bounds.Height\" Mode=\"OneWay\" /></TextBlock.Text></TextBlock>", "Bounds", "Height")
			.SetName("{m}(binding element)");

		yield return new TestCaseData("<Border Background=\"{TemplateBinding Background, Mode=OneWay}\" />", "Background")
			.SetName("{m}(template binding)");

		yield return new TestCaseData("<TextBox Text=\"{Binding Name, Mode=TwoWay}\" />", "Name", "Text")
			.SetName("{m}(target of a two-way binding)");

		yield return new TestCaseData("<Border IsValid=\"{Binding Valid, Mode=OneWayToSource}\" />", "Valid", "IsValid")
			.SetName("{m}(target of a one-way-to-source binding)");

		yield return new TestCaseData("<TextBox Text=\"{Binding Name}\" />", "Name", "Text")
			.SetName("{m}(target of a binding without a mode)");

		yield return new TestCaseData("<Setter Property=\"Width\" Value=\"{Binding Size}\" />", "Size", "Width")
			.SetName("{m}(target of a setter)");

		yield return new TestCaseData("<TextBlock Text=\"{x:Static prop:Strings.Close}\" />", "Close")
			.SetName("{m}(static member)");

		yield return new TestCaseData("<TextBlock Text=\"{x:Static Member=prop:Strings.Close}\" />", "Close")
			.SetName("{m}(named static member)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Name, Mode=OneWay, Converter={x:Static conv:AppConverters.Caption}}\" />", "Name", "Caption")
			.SetName("{m}(nested static member)");

		yield return new TestCaseData("<Style Selector=\"Window[WindowDecorations=Full]\" />", "WindowDecorations")
			.SetName("{m}(condition of a selector)");

		yield return new TestCaseData("<Style Selector=\"Border:not([(Grid.Row)=0])\" />", "Row")
			.SetName("{m}(attached property in a condition)");
	}
	#endregion
}
