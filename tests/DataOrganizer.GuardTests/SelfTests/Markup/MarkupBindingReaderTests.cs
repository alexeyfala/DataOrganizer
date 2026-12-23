using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupBindingReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupBindingReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupBindingReader.Read" />: the target of a binding is the property it sets, without its owner: the
	/// attribute that holds it, the property element around it, or the property of the setter whose value it is; none when
	/// nothing around it names a property.
	/// </summary>
	[TestCase("<TextBlock Text=\"{Binding Name}\" />", "Text")]
	[TestCase("<Border xmlns:a=\"urn:a\" a:Assist.IsOn=\"{Binding Flag}\" />", "IsOn")]
	[TestCase("<TextBlock><TextBlock.Text><Binding Path=\"Name\" /></TextBlock.Text></TextBlock>", "Text")]
	[TestCase("<Setter Property=\"AutomationProperties.Name\" Value=\"{Binding Title}\" />", "Name")]
	[TestCase("<Setter Property=\"Margin\"><Binding Path=\"Gap\" /></Setter>", "Margin")]
	[TestCase("<Setter Property=\"Width\"><Setter.Value><Binding Path=\"Size\" /></Setter.Value></Setter>", "Width")]
	[TestCase("<Grid><Binding Path=\"Size\" /></Grid>", null)]
	public void Read_Finds_The_Property_A_Binding_Sets(string markup, string? expected)
	{
		// Act
		MarkupBinding[] bindings = [.. MarkupBindingReader.Read(XDocument.Parse(markup))];

		// Assert
		bindings.Select(static x => x.Target)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="MarkupBindingReader.Read" />: a multi-binding and the binding inside it set the same property, the one of
	/// the property element or of the setter around them.
	/// </summary>
	[TestCase("<Button><Button.IsVisible><MultiBinding><Binding Path=\"Shown\" /></MultiBinding></Button.IsVisible></Button>")]
	[TestCase("<Setter Property=\"IsVisible\"><MultiBinding><Binding Path=\"Shown\" /></MultiBinding></Setter>")]
	public void Read_Gives_A_Multi_Binding_And_Its_Bindings_One_Property(string markup)
	{
		// Act
		MarkupBinding[] bindings = [.. MarkupBindingReader.Read(XDocument.Parse(markup))];

		// Assert
		bindings.Select(static x => x.TypeName)
			.Should()
			.Equal("MultiBinding", "Binding");

		bindings.Select(static x => x.Target)
			.Should()
			.Equal("IsVisible", "IsVisible");
	}

	/// <summary>
	/// <see cref="MarkupBindingReader.Read" />: a value that is no binding gives none.
	/// </summary>
	[TestCase("<TextBlock Text=\"Name\" />")]
	[TestCase("<TextBlock Text=\"{StaticResource Name}\" />")]
	[TestCase("<TextBlock Text=\"{x:Static Texts.Name}\" />")]
	public void Read_Leaves_Out_What_Is_No_Binding(string markup)
	{
		// Act
		MarkupBinding[] bindings = [.. MarkupBindingReader.Read(XDocument.Parse(markup))];

		// Assert
		bindings
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MarkupBindingReader.Read" />: a binding gives its type, its path, positional or named, and its mode, as a
	/// markup extension and as an element.
	/// </summary>
	[TestCase("<TextBlock Text=\"{Binding Name, Mode=TwoWay}\" />", "Binding", "Name", "TwoWay")]
	[TestCase("<TextBlock Text=\"{CompiledBinding Path=Items.Count}\" />", "CompiledBinding", "Items.Count", null)]
	[TestCase("<TextBlock Text=\"{ReflectionBinding}\" />", "ReflectionBinding", null, null)]
	[TestCase("<Border Background=\"{TemplateBinding Background}\" />", "TemplateBinding", "Background", null)]
	[TestCase("<TextBlock><TextBlock.Text><Binding Path=\"Name\" Mode=\"OneWay\" /></TextBlock.Text></TextBlock>", "Binding", "Name", "OneWay")]
	public void Read_Takes_The_Type_The_Path_And_The_Mode_Of_A_Binding(
		string markup,
		string typeName,
		string? path,
		string? mode)
	{
		// Act
		MarkupBinding[] bindings = [.. MarkupBindingReader.Read(XDocument.Parse(markup))];

		// Assert
		bindings.Select(static x => x.TypeName)
			.Should()
			.Equal(typeName);

		bindings.Select(static x => x.Path)
			.Should()
			.Equal(path);

		bindings.Select(static x => x.Mode)
			.Should()
			.Equal(mode);
	}
	#endregion
}
