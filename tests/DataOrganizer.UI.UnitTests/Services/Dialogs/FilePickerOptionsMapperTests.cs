using Avalonia.Platform.Storage;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.UI.Services.Dialogs;
using System.Linq;

namespace DataOrganizer.UI.UnitTests.Services.Dialogs;

/// <summary>
/// Tests of <see cref="FilePickerOptionsMapper" /> type.
/// </summary>
[TestFixture]
internal sealed class FilePickerOptionsMapperTests
{
	#region Methods
	/// <summary>
	/// <see cref="FilePickerOptionsMapper.ToOpenOptions" />: the options keep the choice of many files, the title and the
	/// file types in their order.
	/// </summary>
	[Test]
	public void ToOpenOptions_Keeps_The_Parameters([Values] bool allowMultiple)
	{
		// Arrange
		FileOpenParameters parameters = new()
		{
			AllowMultiple = allowMultiple,
			FileTypes =
			[
				new()
				{
					MimeTypes = ["application/json"],
					Name = "JSON File",
					Patterns = ["*.json"]
				},
				new()
				{
					MimeTypes = null,
					Name = "Executable",
					Patterns = ["*.exe"]
				}
			],
			Title = "Select"
		};

		// Act
		FilePickerOpenOptions result = FilePickerOptionsMapper.ToOpenOptions(parameters);

		// Assert
		result.AllowMultiple
			.Should()
			.Be(allowMultiple);

		result.Title
			.Should()
			.Be("Select");

		result.FileTypeFilter!.Select(static x => x.Name)
			.Should()
			.Equal("JSON File", "Executable");

		result.FileTypeFilter!.Select(static x => x.MimeTypes)
			.Should()
			.BeEquivalentTo<string[]?>(
				[["application/json"], null],
				static x => x.WithStrictOrdering());

		result.FileTypeFilter!.Select(static x => x.Patterns)
			.Should()
			.BeEquivalentTo<string[]?>(
				[["*.json"], ["*.exe"]],
				static x => x.WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="FilePickerOptionsMapper.ToSaveOptions" />: the options keep the extension, the overwrite question, the
	/// suggested name, the title and the file types.
	/// </summary>
	[Test]
	public void ToSaveOptions_Keeps_The_Parameters([Values] bool showOverwritePrompt)
	{
		// Arrange
		FileSaveParameters parameters = new()
		{
			DefaultExtension = "json",
			FileTypes =
			[
				new()
				{
					MimeTypes = ["application/xml"],
					Name = "XML File",
					Patterns = ["*.xml"]
				}
			],
			ShowOverwritePrompt = showOverwritePrompt,
			SuggestedFileName = "DataOrganizer",
			Title = "Save as"
		};

		// Act
		FilePickerSaveOptions result = FilePickerOptionsMapper.ToSaveOptions(parameters);

		// Assert
		result.DefaultExtension
			.Should()
			.Be("json");

		result.ShowOverwritePrompt
			.Should()
			.Be(showOverwritePrompt);

		result.SuggestedFileName
			.Should()
			.Be("DataOrganizer");

		result.Title
			.Should()
			.Be("Save as");

		result.FileTypeChoices!.Select(static x => x.Name)
			.Should()
			.Equal("XML File");

		result.FileTypeChoices!.Select(static x => string.Join(", ", x.Patterns!))
			.Should()
			.Equal("*.xml");

		result.FileTypeChoices!.Select(static x => string.Join(", ", x.MimeTypes!))
			.Should()
			.Equal("application/xml");
	}
	#endregion
}
