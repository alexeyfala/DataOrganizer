using AwesomeAssertions;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Enums;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Services;
using System.Text.Json;

namespace DataOrganizer.Infrastructure.UnitTests.Settings.Dto;

/// <summary>
/// Guards that the window settings left by an earlier build still open.
/// </summary>
[TestFixture]
internal sealed class WindowSettingsFormatCompatibilityTests
{
	#region Data
	/// <summary>
	/// Settings of the console window that keep only the font size.
	/// </summary>
	private const string PartialConsoleSettings = """
		{
		  "FontSize": 12.5
		}
		""";

	/// <summary>
	/// Settings of the console window as an earlier build wrote them.
	/// </summary>
	private const string RecordedConsoleSettings = """
		{
		  "FontSize": 16.5,
		  "IsTopmost": true,
		  "WindowState": 2,
		  "WordWrap": true,
		  "Size": {
		    "IsEmpty": false,
		    "Width": 1024,
		    "Height": 768
		  },
		  "X": 120,
		  "Y": 80
		}
		""";

	/// <summary>
	/// Settings of the content search as an earlier build wrote them.
	/// </summary>
	private const string RecordedContentSearchSettings = """
		{
		  "Height": 312.5
		}
		""";

	/// <summary>
	/// Settings of the copy history as an earlier build wrote them.
	/// </summary>
	private const string RecordedCopyHistorySettings = """
		{
		  "ItemIds": [
		    "89385883-64dd-486b-a08f-45cef8fc6b4a",
		    "968751c7-fdf6-49fb-8259-ad2fb23eccf7"
		  ],
		  "SelectedItemId": "968751c7-fdf6-49fb-8259-ad2fb23eccf7"
		}
		""";

	/// <summary>
	/// Settings of the editor window as an earlier build wrote them.
	/// </summary>
	private const string RecordedEditorSettings = """
		{
		  "IsReadOnly": true,
		  "IsTopmost": true,
		  "NavigationColumnWidth": 312.5,
		  "WindowState": 2,
		  "Size": {
		    "IsEmpty": false,
		    "Width": 1280,
		    "Height": 800
		  },
		  "X": -1500,
		  "Y": 40
		}
		""";

	/// <summary>
	/// Settings of the notepad window as an earlier build wrote them.
	/// </summary>
	private const string RecordedNotepadSettings = """
		{
		  "IsTopmost": true,
		  "WindowState": 0,
		  "Size": {
		    "IsEmpty": false,
		    "Width": 700,
		    "Height": 500
		  },
		  "X": 300,
		  "Y": 200
		}
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the
	/// console window read from a file without some keys take the defaults for the missing ones.
	/// </summary>
	[Test]
	public void Deserialize_Reads_A_Console_File_Without_Some_Keys_With_The_Defaults()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		ConsoleWindowSettings? result = sut.Deserialize<ConsoleWindowSettings>(
			PartialConsoleSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new ConsoleWindowSettings
			{
				FontSize = 12.5
			});
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the
	/// console window that an earlier build wrote are read whole.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Console_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		ConsoleWindowSettings? result = sut.Deserialize<ConsoleWindowSettings>(
			RecordedConsoleSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new ConsoleWindowSettings
			{
				FontSize = 16.5,
				IsTopmost = true,
				Size = new(1024, 768),
				WindowState = WindowShowState.Maximized,
				WordWrap = true,
				X = 120,
				Y = 80
			});
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the content
	/// search that an earlier build wrote are read whole.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Content_Search_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		ContentSearchViewSettings? result = sut.Deserialize<ContentSearchViewSettings>(
			RecordedContentSearchSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new ContentSearchViewSettings
			{
				Height = 312.5
			});
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the copy
	/// history that an earlier build wrote are read whole, the files in their order.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Copy_History_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		CopyHistoryViewSettings? result = sut.Deserialize<CopyHistoryViewSettings>(
			RecordedCopyHistorySettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(
				new CopyHistoryViewSettings
				{
					ItemIds =
					[
						new("89385883-64dd-486b-a08f-45cef8fc6b4a"),
						new("968751c7-fdf6-49fb-8259-ad2fb23eccf7")
					],
					SelectedItemId = new("968751c7-fdf6-49fb-8259-ad2fb23eccf7")
				},
				static x => x.WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the editor
	/// window that an earlier build wrote are read whole.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Editor_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		EditorWindowSettings? result = sut.Deserialize<EditorWindowSettings>(
			RecordedEditorSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new EditorWindowSettings
			{
				IsReadOnly = true,
				IsTopmost = true,
				NavigationColumnWidth = 312.5,
				Size = new(1280, 800),
				WindowState = WindowShowState.Maximized,
				X = -1500,
				Y = 40
			});
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the
	/// notepad window that an earlier build wrote are read whole.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Notepad_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		NotepadWindowSettings? result = sut.Deserialize<NotepadWindowSettings>(
			RecordedNotepadSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(new NotepadWindowSettings
			{
				IsTopmost = true,
				Size = new(700, 500),
				WindowState = WindowShowState.Normal,
				X = 300,
				Y = 200
			});
	}
	#endregion
}
