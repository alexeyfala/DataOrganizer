using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards the markup against style classes and resource keys that nothing in the application uses.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class UnusedStylingTests
{
	#region Data
	/// <summary>
	/// Attribute that sets the classes of an element.
	/// </summary>
	private const string ClassesAttributeName = "Classes";

	/// <summary>
	/// Start of the repository-relative path of every C# file of the application project.
	/// </summary>
	private const string ProjectCodePath = $"{RepositoryFiles.SourcePrefix}{RepositoryFiles.ProjectFolder}/";

	/// <summary>
	/// Attribute of a style that holds its selector.
	/// </summary>
	private const string SelectorAttributeName = "Selector";

	/// <summary>
	/// Start of the name of an attribute or a property element that sets one class, the class following it.
	/// </summary>
	private const string SingleClassPrefix = $"{ClassesAttributeName}.";

	/// <summary>
	/// Style classes that only a package sets: Material.Avalonia sets <c>no-transitions</c>.
	/// </summary>
	private static readonly string[] PackageClasses = ["no-transitions"];

	/// <summary>
	/// Resource keys that only a package theme reads: Material.Avalonia reads <c>ButtonToggledOpacity</c>,
	/// Avalonia.Themes.Fluent the two font keys.
	/// </summary>
	private static readonly string[] PackageKeys =
	[
		"ButtonToggledOpacity",
		"ContentControlThemeFontFamily",
		"ControlContentThemeFontSize"
	];
	#endregion

	#region Methods
	/// <summary>
	/// Every key the markup declares as a string is referenced by the markup or named by the code, in a string literal or
	/// a <c>nameof</c>, the keys only a package theme reads left out. A key written as a type serves every control of it.
	/// </summary>
	[Test]
	public void Markup_Uses_Every_Resource_Key_It_Declares()
	{
		// Arrange
		MarkupFile[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		HashSet<string> used =
		[
			.. markup.SelectMany(static x => MarkupResourceKeys.ReadReferenced(x.Document)),
			.. ReadCodeLiterals(),
			.. ReadCodeNameofNames(),
			.. PackageKeys
		];

		// Act
		string[] unused =
		[
			.. markup.SelectMany(file => MarkupResourceKeys
				.ReadDeclared(file.Document)
				.Where(x => !x.Value.StartsWith('{', StringComparison.Ordinal) && !used.Contains(x.Value))
				.Select(x => Describe(file.FilePath, x, x.Value)))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		unused
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// Every class a style selects is set by the markup, in <c>Classes</c> or in an attribute or a property element of one
	/// class, or named by a string literal of the code, the classes only a package sets left out.
	/// </summary>
	[Test]
	public void Markup_Uses_Every_Style_Class_It_Selects()
	{
		// Arrange
		MarkupFile[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		HashSet<string> used =
		[
			.. markup.SelectMany(static x => ReadSetClasses(x.Document)),
			.. ReadCodeLiterals(),
			.. PackageClasses
		];

		// Act
		string[] unused =
		[
			.. markup.SelectMany(file => ReadSelectedClasses(file.Document)
				.Where(x => !used.Contains(x.Name))
				.Select(x => Describe(file.FilePath, x.Selector, x.Name)))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		unused
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Describes a name for a failure: the file and the line of the attribute that holds it, then the name.
	/// </summary>
	private static string Describe(
		string filePath,
		XAttribute attribute,
		string name)
	{
		return $"{Path.GetFileName(filePath)}:{((IXmlLineInfo)attribute).LineNumber} {name}";
	}

	/// <summary>
	/// Reads the string literals of the C# files of the application project.
	/// </summary>
	private static IEnumerable<string> ReadCodeLiterals()
	{
		return ReadProjectCode()
			.SelectMany(static x => x.DescendantTokens())
			.Where(static x => x.IsKind(SyntaxKind.StringLiteralToken))
			.Select(static x => x.ValueText);
	}

	/// <summary>
	/// Reads the names the <c>nameof</c> expressions of the C# files of the application project give.
	/// </summary>
	private static IEnumerable<string> ReadCodeNameofNames()
	{
		return ReadProjectCode()
			.SelectMany(static x => x.DescendantNodes().OfType<InvocationExpressionSyntax>())
			.Where(static x => x.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" })
			.Select(static x => x.ArgumentList.DescendantTokens().Last(static token => token.IsKind(SyntaxKind.IdentifierToken)).ValueText);
	}

	/// <summary>
	/// Reads the syntax roots of the C# files of the application project.
	/// </summary>
	private static IEnumerable<SyntaxNode> ReadProjectCode()
	{
		return SourceSyntax
			.GetTrees()
			.Where(static x => x.FilePath.StartsWith(ProjectCodePath, StringComparison.Ordinal))
			.Select(static x => x.GetRoot());
	}

	/// <summary>
	/// Reads the classes the style selectors of a markup file select, each with its selector.
	/// </summary>
	private static IEnumerable<SelectedClass> ReadSelectedClasses(XDocument document)
	{
		IEnumerable<XAttribute> selectors = document
			.Descendants()
			.Select(static x => x.Attribute(SelectorAttributeName))
			.OfType<XAttribute>();

		return selectors.SelectMany(static selector => SelectorClassRegex()
			.Matches(selector.Value)
			.Select(match => new SelectedClass(selector, match.Groups["class"].Value)));
	}

	/// <summary>
	/// Reads the classes a markup file sets: the names in a <c>Classes</c> attribute and the class of an attribute or a
	/// property element that sets one class, the latter for a value an attribute cannot hold, as a multi-binding.
	/// </summary>
	private static IEnumerable<string> ReadSetClasses(XDocument document)
	{
		XElement[] elements = [.. document.Descendants()];

		XAttribute[] attributes = [.. elements.Attributes()];

		return
		[
			.. attributes
				.Where(static x => x.Name.LocalName == ClassesAttributeName)
				.SelectMany(static x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
			.. attributes
				.Select(static x => x.Name.LocalName)
				.Concat(elements.Select(static x => x.Name.LocalName))
				.Where(static x => x.StartsWith(SingleClassPrefix, StringComparison.Ordinal))
				.Select(static x => x[SingleClassPrefix.Length..])
		];
	}

	/// <summary>
	/// Matches a class of a style selector: a dot and a name outside a property condition in brackets.
	/// </summary>
	[GeneratedRegex(@"(?<!\[[^\]]*)\.(?<class>[A-Za-z_][\w-]*)")]
	private static partial Regex SelectorClassRegex();
	#endregion

	#region Nested Types
	/// <summary>
	/// A class a style selector selects.
	/// </summary>
	/// <param name="Selector">Selector attribute that names the class.</param>
	/// <param name="Name">Name of the class.</param>
	private sealed record SelectedClass(XAttribute Selector, string Name);
	#endregion
}
