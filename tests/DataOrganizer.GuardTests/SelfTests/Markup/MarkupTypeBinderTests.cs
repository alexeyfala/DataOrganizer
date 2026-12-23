using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.GuardTests.TestHelpers.Code.Factories;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.SelfTests.Markup;

/// <summary>
/// Tests of <see cref="MarkupTypeBinder" /> type.
/// </summary>
[TestFixture]
internal sealed class MarkupTypeBinderTests
{
	#region Methods
	/// <summary>
	/// <see cref="MarkupTypeBinder.FindType(Compilation, XElement, string)" />: a name is found in the namespace of its
	/// prefix, a markup extension also without the end of its name; a name without a prefix, with an unknown one or with
	/// one that stands for no namespace of the code gives none, as does a type the code does not declare.
	/// </summary>
	[TestCase("v:A", "N.V.A")]
	[TestCase("v:Resolve", "N.V.ResolveExtension")]
	[TestCase("v:Missing", null)]
	[TestCase("A", null)]
	[TestCase("w:A", null)]
	[TestCase("x:A", null)]
	public void FindType_Finds_The_Type_In_The_Namespace_Of_The_Prefix(string name, string? expected)
	{
		// Arrange
		CSharpCompilation compilation = CompilationFactory.CreateCompilation(
			SourceMarkup.Parse("class A { } namespace N.V { class A { } class ResolveExtension { } }"));

		XElement scope = XElement.Parse("<E xmlns:v=\"using:N.V\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" />");

		// Act
		INamedTypeSymbol? type = MarkupTypeBinder.FindType(
			compilation,
			scope,
			name);

		string? typeName = type?.ToDisplayString();

		// Assert
		typeName
			.Should()
			.Be(expected);
	}
	#endregion
}
