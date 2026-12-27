using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards that no markup or code lets the scroll bars of the app hide again, so that a scroll bar keeps its width while
/// the pointer is away from it.
/// </summary>
[Guard]
[TestFixture]
internal sealed partial class ScrollBarAutoHideSourceTests
{
	#region Data
	/// <summary>
	/// Name of the property that lets the scroll bars of a scroll viewer hide.
	/// </summary>
	private const string AllowAutoHideName = "AllowAutoHide";
	#endregion

	#region Methods
	/// <summary>
	/// No source file of the application turns the hiding of scroll bars on: by the property, by its field in a call or by
	/// its attached setter.
	/// </summary>
	[Test]
	public void Code_Never_Lets_Scroll_Bars_Hide()
	{
		// Arrange
		TextFile[] code = [.. RepositoryFiles.EnumerateSourceCode()];

		// Act
		string[] files = [.. code
			.Where(static x => AutoHideOnRegex().IsMatch(CodeText.WithoutCommentsAndLiterals(x.Text)))
			.Select(static x => x.FilePath)];

		// Assert
		code
			.Should()
			.NotBeEmpty();

		files
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// No attribute or setter of the markup turns the hiding of scroll bars on.
	/// </summary>
	[Test]
	public void Markup_Never_Lets_Scroll_Bars_Hide()
	{
		// Arrange
		MarkupFile[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		// Act
		string[] places =
		[
			.. markup.SelectMany(static file => file
				.Document
				.Descendants()
				.Where(TurnsAutoHideOn)
				.Select(element => $"{Path.GetFileName(file.FilePath)}:{((IXmlLineInfo)element).LineNumber}"))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		places
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// An assignment of <c>true</c> to the hiding of scroll bars: to the property, to its field in a call or by its
	/// attached setter.
	/// </summary>
	[GeneratedRegex(@"\bAllowAutoHide(?:Property)?\s*[=,]\s*true\b|\bSetAllowAutoHide\s*\([^;]*,\s*true\s*\)")]
	private static partial Regex AutoHideOnRegex();

	/// <summary>
	/// Whether a property of the markup is the hiding of scroll bars, with its owner or without it, an attached one in a
	/// setter standing in parentheses.
	/// </summary>
	private static bool IsAutoHide(string property) => property.Trim('(', ')').Split('.')[^1] == AllowAutoHideName;

	/// <summary>
	/// Whether a value of the markup is <c>True</c>.
	/// </summary>
	private static bool IsTrue(string? value)
	{
		return string.Equals(
			value?.Trim(),
			bool.TrueString,
			StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Whether an element turns the hiding of scroll bars on, by an attribute or as a setter.
	/// </summary>
	private static bool TurnsAutoHideOn(XElement element)
	{
		if (element.Name.LocalName == "Setter")
		{
			return element.Attribute("Property") is { } property
				&& IsAutoHide(property.Value)
				&& IsTrue(element.Attribute("Value")?.Value);
		}

		return element
			.Attributes()
			.Any(static x => IsAutoHide(x.Name.LocalName) && IsTrue(x.Value));
	}
	#endregion
}
