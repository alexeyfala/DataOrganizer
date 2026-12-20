using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using System.Collections.Generic;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupWriteReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupWriteReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupWriteReader.EnumerateBoundNames" />: each source a binding may write back to is found by its name.
	/// </summary>
	[TestCaseSource(nameof(BoundSamples))]
	public void EnumerateBoundNames_Finds_The_Sources_A_Binding_May_Write(string markup, params string[] names)
	{
		// Act
		string[] found = [.. MarkupWriteReader.EnumerateBoundNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.Equal(names);
	}

	/// <summary>
	/// <see cref="MarkupWriteReader.EnumerateBoundNames" />: a binding that never writes its source gives no name.
	/// </summary>
	[TestCaseSource(nameof(NoBoundSamples))]
	public void EnumerateBoundNames_Leaves_Out_What_Never_Writes_Its_Source(string markup)
	{
		// Act
		string[] found = [.. MarkupWriteReader.EnumerateBoundNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MarkupWriteReader.EnumerateSetNames" />: each property the markup sets is found by its name.
	/// </summary>
	[TestCaseSource(nameof(SetSamples))]
	public void EnumerateSetNames_Finds_The_Properties_The_Markup_Sets(string markup, params string[] names)
	{
		// Act
		string[] found = [.. MarkupWriteReader.EnumerateSetNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.Equal(names);
	}

	/// <summary>
	/// <see cref="MarkupWriteReader.EnumerateSetNames" />: a directive of XAML, a namespace and a design-time value set no
	/// property.
	/// </summary>
	[TestCaseSource(nameof(NoSetSamples))]
	public void EnumerateSetNames_Leaves_Out_What_Sets_No_Property(string markup)
	{
		// Act
		string[] found = [.. MarkupWriteReader.EnumerateSetNames(XDocument.Parse(markup))];

		// Assert
		found
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Samples paired with the names of the sources their bindings may write back to.
	/// </summary>
	private static IEnumerable<TestCaseData> BoundSamples()
	{
		yield return new TestCaseData("<TextBox Text=\"{Binding Name, Mode=TwoWay}\" />", "Name")
			.SetName("{m}(two-way)");

		yield return new TestCaseData("<Border IsValid=\"{Binding Valid, Mode=OneWayToSource}\" />", "Valid")
			.SetName("{m}(one-way-to-source)");

		yield return new TestCaseData("<TextBox Text=\"{Binding Name}\" />", "Name")
			.SetName("{m}(without a mode)");

		yield return new TestCaseData("<TextBox Text=\"{CompiledBinding Path=Item.Title, Mode=TwoWay}\" />", "Title")
			.SetName("{m}(last member of the path)");

		yield return new TestCaseData("<TextBox Text=\"{ReflectionBinding Name, Mode=TwoWay}\" />", "Name")
			.SetName("{m}(reflection binding)");
	}

	/// <summary>
	/// Samples whose bindings never write their source.
	/// </summary>
	private static IEnumerable<TestCaseData> NoBoundSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"{Binding Name, Mode=OneWay}\" />")
			.SetName("{m}(one-way)");

		yield return new TestCaseData("<TextBlock Text=\"{Binding Name, Mode=OneTime}\" />")
			.SetName("{m}(one-time)");

		yield return new TestCaseData("<Border Background=\"{TemplateBinding Background}\" />")
			.SetName("{m}(template binding)");

		yield return new TestCaseData("<TextBox Text=\"{Binding Mode=TwoWay}\" />")
			.SetName("{m}(binding without a path)");
	}

	/// <summary>
	/// Samples that set no property.
	/// </summary>
	private static IEnumerable<TestCaseData> NoSetSamples()
	{
		yield return new TestCaseData("<Border xmlns:x=\"urn:x\" x:Name=\"Frame\" />")
			.SetName("{m}(directive)");

		yield return new TestCaseData("<Border xmlns=\"urn:a\" />")
			.SetName("{m}(namespace)");

		yield return new TestCaseData("<Border xmlns:d=\"urn:d\" d:DesignWidth=\"100\" />")
			.SetName("{m}(design-time value)");
	}

	/// <summary>
	/// Samples paired with the names of the properties they set.
	/// </summary>
	private static IEnumerable<TestCaseData> SetSamples()
	{
		yield return new TestCaseData("<TextBlock Text=\"Name\" />", "Text")
			.SetName("{m}(attribute)");

		yield return new TestCaseData("<TextBlock Grid.Row=\"1\" />", "Row")
			.SetName("{m}(attached property)");

		yield return new TestCaseData("<Border xmlns:a=\"urn:a\" a:Assist.IsOn=\"True\" />", "IsOn")
			.SetName("{m}(attached property with a prefix)");

		yield return new TestCaseData("<TextBlock><TextBlock.Text>Name</TextBlock.Text></TextBlock>", "Text")
			.SetName("{m}(property element)");
	}
	#endregion
}
