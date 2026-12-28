using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards that a button with a cross tells by its style whether it closes or deletes, as the cross alone does not.
/// </summary>
[Guard]
[TestFixture]
internal sealed class CloseButtonStyleTests
{
	#region Data
	/// <summary>
	/// Property of the color of a button.
	/// </summary>
	private const string ForegroundProperty = "Foreground";

	/// <summary>
	/// Property of the kind of an icon.
	/// </summary>
	private const string KindProperty = "Kind";

	/// <summary>
	/// Kinds of the icons that show a cross.
	/// </summary>
	private static readonly string[] CrossKinds =
	[
		"Close",
		"CloseThick"
	];

	/// <summary>
	/// Markup extensions that give a button an icon.
	/// </summary>
	private static readonly string[] IconExtensions =
	[
		"materialIcons:MaterialIconExt",
		"materialIcons:MaterialIconTextExt"
	];

	/// <summary>
	/// Style classes of a button that closes and of a button that deletes.
	/// </summary>
	private static readonly string[] PurposeClasses =
	[
		"CloseButtonStyle",
		"DeleteButtonStyle"
	];
	#endregion

	#region Methods
	/// <summary>
	/// A button with a cross has the style class of a button that closes or of one that deletes.
	/// </summary>
	[Test]
	public void Buttons_With_A_Cross_Have_A_Style_By_Purpose()
	{
		// Arrange
		MarkupElement[] buttons = [.. FindButtonsWithCross()];

		// Act
		string[] unstyled = [.. buttons
			.Where(static x => !MarkupClassReader.ReadClasses(x.Element).Intersect(PurposeClasses).Any())
			.Select(static x => x.Describe())];

		// Assert
		buttons
			.Should()
			.NotBeEmpty();

		unstyled
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// A button with a cross sets no color in place, as a local value wins over its style.
	/// </summary>
	[Test]
	public void Buttons_With_A_Cross_Leave_The_Color_To_The_Style()
	{
		// Arrange
		MarkupElement[] buttons = [.. FindButtonsWithCross()];

		// Act
		string[] colored = [.. buttons
			.Where(static x => SetsForeground(x.Element))
			.Select(static x => x.Describe())];

		// Assert
		buttons
			.Should()
			.NotBeEmpty();

		colored
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the buttons of the application whose content shows a cross. An item of a menu names its icon by a property
	/// of its own and is left out.
	/// </summary>
	private static IEnumerable<MarkupElement> FindButtonsWithCross()
	{
		return RepositoryFiles
			.EnumerateProjectMarkup()
			.SelectMany(static markup => markup
				.Document
				.Descendants()
				.Where(static x => IsButton(x) && ShowsCross(x))
				.Select(x => new MarkupElement(markup.FilePath, x)));
	}

	/// <summary>
	/// Whether the element is a button of any kind, such as a toggle button.
	/// </summary>
	private static bool IsButton(XElement element) => element.Name.LocalName.EndsWith("Button", StringComparison.Ordinal);

	/// <summary>
	/// Whether the element is an icon that shows a cross.
	/// </summary>
	private static bool IsCross(XElement element)
	{
		return element.Name.LocalName == "MaterialIcon" && CrossKinds.Contains(element.Attribute(KindProperty)?.Value);
	}

	/// <summary>
	/// Whether the element sets its color by an attribute or a property element.
	/// </summary>
	private static bool SetsForeground(XElement element)
	{
		return element.Attribute(ForegroundProperty) is not null
			|| element.Element(element.Name.Namespace + $"{element.Name.LocalName}.{ForegroundProperty}") is not null;
	}

	/// <summary>
	/// Whether the button shows a cross: by a markup extension, or by an icon inside it that belongs to no button nested
	/// in it.
	/// </summary>
	private static bool ShowsCross(XElement button)
	{
		return MarkupExtensionReader
			.EnumerateExtensions(button)
			.Any(static x => IconExtensions.Contains(x.TypeName) && x.Arguments.Any(static argument => argument.Name == KindProperty && CrossKinds.Contains(argument.Literal)))
			|| button
				.Descendants()
				.Any(x => IsCross(x) && x.Ancestors().First(IsButton) == button);
	}
	#endregion
}
