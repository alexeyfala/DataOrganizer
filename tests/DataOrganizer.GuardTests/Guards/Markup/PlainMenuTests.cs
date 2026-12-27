using Avalonia.Controls;
using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Code;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using DataOrganizer.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards that every menu of the app is a <c>LazyMenuFlyout</c> of <c>FlyoutButton</c>s, which share one look: no plain
/// menu of Avalonia in the markup or the code.
/// </summary>
[Guard]
[TestFixture]
internal sealed class PlainMenuTests
{
	#region Data
	/// <summary>
	/// Name of the property that gives a control a plain context menu.
	/// </summary>
	private static readonly string ContextMenuPropertyName = Control.ContextMenuProperty.Name;

	/// <summary>
	/// Plain menus of Avalonia and their items, which look unlike the menus of the app.
	/// </summary>
	private static readonly Type[] PlainMenuTypes =
	[
		typeof(ContextMenu),
		typeof(Menu),
		typeof(MenuFlyout),
		typeof(MenuItem)
	];
	#endregion

	#region Methods
	/// <summary>
	/// The compiled code of the app, its markup included, builds with <c>new</c> no plain menu, nor a class derived from one.
	/// </summary>
	[Test]
	public void Code_Builds_No_Plain_Menu()
	{
		// Arrange
		Type[] built = [.. IlCallReader.ReadBuiltTypes(typeof(App).Assembly)];

		// Act
		string[] plainMenus = [.. built
			.Where(static x => PlainMenuTypes.Any(x.IsAssignableTo))
			.Select(static x => x.FullName!)];

		// Assert
		built
			.Should()
			.NotBeEmpty();

		plainMenus
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// The markup neither shows a plain menu nor sets a context menu: no element, property element, attribute or setter
	/// names one.
	/// </summary>
	[Test]
	public void Markup_Has_No_Plain_Menu()
	{
		// Arrange
		MarkupFile[] markup = [.. RepositoryFiles.EnumerateProjectMarkup()];

		HashSet<string> typeNames = [.. PlainMenuTypes.Select(static x => x.Name)];

		// Act
		string[] plainMenus =
		[
			.. markup.SelectMany(file => file
				.Document
				.Descendants()
				.Where(element => NamesPlainMenu(element, typeNames))
				.Select(element => $"{Path.GetFileName(file.FilePath)}:{((IXmlLineInfo)element).LineNumber}"))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		plainMenus
			.Should()
			.HaveCount(0);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Whether an element names a plain menu: as its own type, as the owner of a property it sets, or by the property of
	/// a context menu.
	/// </summary>
	private static bool NamesPlainMenu(XElement element, HashSet<string> typeNames)
	{
		if (typeNames.Contains(element.Name.LocalName))
		{
			return true;
		}

		return ReadProperties(element).Any(property => property.Split('.') switch
		{
			[var name] => name == ContextMenuPropertyName,
			[var owner, var name] => typeNames.Contains(owner[(owner.IndexOf(':', StringComparison.Ordinal) + 1)..]) || name == ContextMenuPropertyName,
			_ => false
		});
	}

	/// <summary>
	/// Reads the properties an element sets, each with its owner if it names one: as a property element, by its
	/// attributes, or by the property of a setter.
	/// </summary>
	private static IEnumerable<string> ReadProperties(XElement element)
	{
		IEnumerable<string> properties = element
			.Attributes()
			.Where(static x => !x.IsNamespaceDeclaration)
			.Select(static x => x.Name.LocalName);

		if (element.Name.LocalName.Contains('.', StringComparison.Ordinal))
		{
			properties = properties.Append(element.Name.LocalName);
		}

		if (element.Name.LocalName == "Setter" && element.Attribute("Property") is { } property)
		{
			// An attached property in a setter stands in parentheses.
			properties = properties.Append(property.Value.Trim('(', ')'));
		}

		return properties;
	}
	#endregion
}
