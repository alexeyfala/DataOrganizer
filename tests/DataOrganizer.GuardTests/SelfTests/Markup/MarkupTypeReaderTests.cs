using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Dto;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using Microsoft.CodeAnalysis.CSharp;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupTypeReader" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupTypeReaderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupTypeReader.FindReferences" />: a type is found in the name of an element or of its property, in an
	/// attached property, in a value, in a selector and in a text.
	/// </summary>
	[TestCase("<v:A />")]
	[TestCase("<v:A.P />")]
	[TestCase("<E v:A.P=\"1\" />")]
	[TestCase("<E P=\"{x:Type v:A}\" />")]
	[TestCase("<E P=\"{Binding Q, Converter={x:Static v:A.Q}}\" />")]
	[TestCase("<E P=\"E v|A.q\" />")]
	[TestCase("<E>v:A</E>")]
	public void FindReferences_Finds_The_Type_The_Markup_Names(string element)
	{
		// Act
		SourceTypeReference[] found = FindReferences(CreateDocument(element));

		// Assert
		found.Select(static x => x.Type.Name)
			.Should()
			.Equal("A");
	}

	/// <summary>
	/// <see cref="MarkupTypeReader.FindReferences" />: a name without a prefix, a prefix of another namespace and the class
	/// the document builds name no type.
	/// </summary>
	[TestCase("<A />")]
	[TestCase("<E P=\"A\" />")]
	[TestCase("<E P=\"{x:Type x:A}\" />")]
	[TestCase("<E />", "N.A")]
	public void FindReferences_Leaves_Out_What_Names_No_Type(string element, string className = "N.C")
	{
		// Act
		SourceTypeReference[] found = FindReferences(CreateDocument(element, className));

		// Assert
		found
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="MarkupTypeReader.FindReferences" />: the class the document builds is the one that names the types; a
	/// document that builds none has no such type.
	/// </summary>
	[TestCase("N.C", "C")]
	[TestCase(null, null)]
	public void FindReferences_Reads_The_Class_Of_The_Document(string? className, string? expected)
	{
		// Act
		SourceTypeReference[] found = FindReferences(CreateDocument("<v:A />", className));

		// Assert
		found.Select(static x => x.Referrer?.Name)
			.Should()
			.Equal(expected);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a document with an element inside its root, which builds the given class.
	/// </summary>
	private static XDocument CreateDocument(string element, string? className = null)
	{
		string classAttribute = className is null ? string.Empty : $"x:Class=\"{className}\"";

		return XDocument.Parse(
			$"<Root xmlns:v=\"using:N\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" {classAttribute}>{element}</Root>");
	}

	/// <summary>
	/// Finds the places of a document that name the classes <c>A</c> and <c>C</c> of the namespace <c>N</c>.
	/// </summary>
	private static SourceTypeReference[] FindReferences(XDocument document)
	{
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("namespace N { class A { } class C { } }"));

		return [.. MarkupTypeReader.FindReferences(compilation, document)];
	}
	#endregion
}
