using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards the order of the attributes in the markup by the settings of XAML Styler, whether the extension is installed
/// or not.
/// </summary>
[Guard]
[TestFixture]
internal sealed class XamlStylerAttributeOrderTests
{
	#region Methods
	/// <summary>
	/// The attributes of every element of every markup file stand in the order XAML Styler gives them.
	/// </summary>
	[Test]
	public void Attributes_Stand_In_The_Order_Of_XAML_Styler()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFile.Read();

		TextFile[] markup = [.. RepositoryFiles.EnumerateRepositoryFiles("*.axaml")];

		// Act
		string[] violations =
		[
			.. XamlStylerAttributeOrderRules.FindUnsupportedSettings(settings),
			.. markup.SelectMany(file => XamlStylerAttributeOrderRules
				.FindViolations(file.Text, settings)
				.Select(x => x.Describe(file.FilePath)))
		];

		// Assert
		markup
			.Should()
			.NotBeEmpty();

		violations
			.Should()
			.HaveCount(0);
	}
	#endregion
}
