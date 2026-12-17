using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Notepad.Dto;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Services;
using System;
using System.Text.Json;

namespace DataOrganizer.Documents.UnitTests.Notepad.Dto;

/// <summary>
/// Guards that the notepad tabs left by an earlier build still open, and that those of numbered texts give way to the
/// files.
/// </summary>
[TestFixture]
internal sealed class NotepadViewSettingsFormatCompatibilityTests
{
	#region Data
	/// <summary>
	/// Tabs of the notepad as an earlier build wrote them, with the caret position of the engine.
	/// </summary>
	private const string RecordedNotepadViewSettings = """
		{
		  "SelectedTabFileName": "plan.txt",
		  "Tabs": [
		    {
		      "EditorState": {
		        "Bookmarks": [
		          3,
		          7
		        ],
		        "CaretPosition": {
		          "Location": {
		            "Line": 3,
		            "Column": 5,
		            "IsEmpty": false
		          },
		          "Line": 3,
		          "Column": 5,
		          "VisualColumn": 4,
		          "IsAtEndOfLine": true
		        },
		        "Encoding": "utf-16",
		        "FoldedBlocks": [
		          12
		        ],
		        "FontSize": 16.5,
		        "ScrollOffset": {
		          "IsEmpty": false,
		          "X": 15,
		          "Y": 480
		        },
		        "SelectionLength": 4,
		        "SelectionStart": 20,
		        "ShowEndOfLine": true,
		        "ShowSpaces": true,
		        "ShowTabs": true,
		        "SyntaxLanguage": "python",
		        "UnfoldedBlocks": [
		          25
		        ],
		        "WordWrap": true
		      },
		      "FileName": "notes.txt",
		      "Split": 0.3
		    },
		    {
		      "EditorState": null,
		      "FileName": "plan.txt",
		      "Split": null
		    }
		  ]
		}
		""";

	/// <summary>
	/// Tabs of the notepad as the builds that named the files of the texts by numbers wrote them.
	/// </summary>
	private const string RecordedNumberedNotepadViewSettings = """
		{
		  "SelectedTabNumber": 2,
		  "Tabs": [
		    {
		      "EditorState": null,
		      "Name": "Notes",
		      "Number": 1,
		      "Split": null
		    }
		  ]
		}
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the tabs of the notepad
	/// that an earlier build wrote are read whole, with the caret of the editor.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Notepad_Tabs_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		NotepadViewSettings? result = sut.Deserialize<NotepadViewSettings>(
			RecordedNotepadViewSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		NotepadViewSettings expected = new()
		{
			SelectedTabFileName = "plan.txt",
			Tabs =
			[
				new()
				{
					EditorState = new FileEditorState
					{
						Bookmarks = [3, 7],
						CaretPosition = new()
						{
							Column = 5,
							IsAtEndOfLine = true,
							Line = 3,
							VisualColumn = 4
						},
						Encoding = "utf-16",
						FoldedBlocks = [12],
						FontSize = 16.5,
						ScrollOffset = new(15, 480),
						SelectionLength = 4,
						SelectionStart = 20,
						ShowEndOfLine = true,
						ShowSpaces = true,
						ShowTabs = true,
						SyntaxLanguage = "python",
						UnfoldedBlocks = [25],
						WordWrap = true
					},
					FileName = "notes.txt",
					Split = 0.3
				},
				new()
				{
					EditorState = null,
					FileName = "plan.txt",
					Split = null
				}
			]
		};

		// A struct is compared by its members, or its arrays would be compared by reference.
		result
			.Should()
			.BeEquivalentTo(
				expected,
				options => options.ComparingByMembers<FileEditorState>().WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the tabs of the notepad
	/// that named their texts by numbers are not read, so the tabs come from the files of the texts alone.
	/// </summary>
	[Test]
	public void Deserialize_Refuses_The_Notepad_Tabs_Of_Numbered_Texts()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		Action act = () => sut.Deserialize<NotepadViewSettings>(
			RecordedNumberedNotepadViewSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		act
			.Should()
			.Throw<JsonException>();
	}
	#endregion
}
