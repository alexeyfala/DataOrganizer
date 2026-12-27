using AwesomeAssertions;
using DataOrganizer.GuardTests.TestHelpers.Markup;
using DataOrganizer.GuardTests.TestHelpers.Markup.Dto;
using DataOrganizer.TestSupport.Guards;
using DataOrganizer.TestSupport.Guards.Attributes;
using DataOrganizer.TestSupport.Guards.Dto;
using System.Linq;

namespace DataOrganizer.GuardTests.Guards.Markup;

/// <summary>
/// Guards the layout of the markup extensions in the markup by the settings of XAML Styler, whether the extension is
/// installed or not.
/// </summary>
[Guard]
[TestFixture]
internal sealed class XamlStylerMarkupExtensionTests
{
	#region Methods
	/// <summary>
	/// Every markup extension of every markup file is laid out as XAML Styler lays it out: on one line, or one argument
	/// per line aligned under the first.
	/// </summary>
	[Test]
	public void Markup_Extensions_Are_Laid_Out_As_XAML_Styler_Lays_Them_Out()
	{
		// Arrange
		XamlStylerSettings settings = XamlStylerSettingsFile.Read();

		TextFile[] markup = [.. RepositoryFiles.EnumerateRepositoryFiles("*.axaml")];

		// Act
		string[] violations =
		[
			.. XamlStylerMarkupExtensionRules.FindUnsupportedSettings(settings),
			.. markup.SelectMany(file => XamlStylerMarkupExtensionRules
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
