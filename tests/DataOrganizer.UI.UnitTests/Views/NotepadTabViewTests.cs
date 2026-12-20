using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using AvaloniaEdit.Document;
using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.Services.Documents;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.UI.Views;
using System.Text;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="NotepadTabView" /> type.
/// </summary>
[TestFixture]
internal sealed class NotepadTabViewTests
{
	#region Data
	/// <summary>
	/// Language of PowerShell scripts.
	/// </summary>
	private const string PowerShellLanguage = "powershell";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DocumentEditorViewModel.DefaultEncoding" />: the encoding found in the bytes of the text reaches the editor,
	/// apart from the one chosen for the text.
	/// </summary>
	[AvaloniaTest]
	public void DefaultEncoding_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		// Bytes of UTF-8, read in UTF-16 by choice.
		viewModel
			.Editor
			.Codec
			.Read(Encoding.UTF8.GetBytes("Text"), Encoding.Unicode.WebName);

		viewModel
			.Editor
			.RefreshEncoding();

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.DefaultEncoding
			.Should()
			.Be(Encoding.UTF8.WebName);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DefaultSyntaxLanguageMark" />: a tab has no file extension, so the list of the
	/// languages marks none as the default.
	/// </summary>
	[AvaloniaTest]
	public void DefaultSyntaxLanguageMark_Is_Not_Set()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.DefaultSyntaxLanguageMark
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Document" />: the text of the tab reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void Document_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.Document
			.Should()
			.BeSameAs(viewModel.Editor.Document.AsTextDocument());
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Document" />: an edit in the editor reaches the text of the tab, and undo takes it
	/// back.
	/// </summary>
	[AvaloniaTest]
	public void Document_Shares_The_Edits_And_The_Undo_With_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		TextDocument document = sut
			.Editor
			.Document!;

		// Act
		document.Insert(0, "Hello");

		string edited = viewModel
			.Editor
			.Document
			.Text;

		document
			.UndoStack
			.Undo();

		// Assert
		edited
			.Should()
			.Be("Hello");

		viewModel.Editor.Document.Text
			.Should()
			.BeEmpty();

		document.UndoStack.CanUndo
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: an encoding chosen in the editor comes back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void Encoding_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.EncodingProperty, "cp866");

		// Assert
		viewModel.Editor.Encoding
			.Should()
			.Be("cp866");
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.Encoding" />: the encoding of the text reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void Encoding_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				Encoding = "cp866"
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.Encoding
			.Should()
			.Be("cp866");
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.EncodingName" />: the name of the encoding of the text reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void EncodingName_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		viewModel
			.Editor
			.RefreshEncoding();

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.EncodingName
			.Should()
			.Be("UTF-8");
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.FindUnreadableEncodingsCommand" />: the editor finds the encodings that cannot read
	/// the text through the command of the tab.
	/// </summary>
	[AvaloniaTest]
	public void FindUnreadableEncodingsCommand_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.FindUnreadableEncodingsCommand
			.Should()
			.BeSameAs(viewModel.Editor.FindUnreadableEncodingsCommand);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.FontSize" />: a font size changed in the editor comes back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void FontSize_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.DocumentFontSizeProperty, 20.0);

		// Assert
		viewModel.Editor.FontSize
			.Should()
			.Be(20.0);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.FontSize" />: the font size of the tab reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void FontSize_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				FontSize = 20.0
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.DocumentFontSize
			.Should()
			.Be(20.0);
	}

	/// <summary>
	/// <see cref="NotepadTabViewModel.IsReadOnly" />: a text that cannot be read is shown read-only.
	/// </summary>
	[AvaloniaTest]
	public void IsReadOnly_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			IsReadOnly = true
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.IsReadOnly
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.IsSplit" />: a split made in the editor comes back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void IsSplit_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.IsSplitProperty, true);

		// Assert
		viewModel.Editor.IsSplit
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.IsSplit" />: the split of the tab reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void IsSplit_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				IsSplit = true
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.IsSplit
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowEndOfLine" />: line endings shown in the editor come back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void ShowEndOfLine_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.ShowEndOfLineProperty, true);

		// Assert
		viewModel.Editor.ShowEndOfLine
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowEndOfLine" />: the line endings of the tab are shown in the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowEndOfLine_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				ShowEndOfLine = true
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.ShowEndOfLine
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowSpaces" />: spaces shown in the editor come back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void ShowSpaces_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.ShowSpacesProperty, true);

		// Assert
		viewModel.Editor.ShowSpaces
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowSpaces" />: the spaces of the tab are shown in the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowSpaces_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				ShowSpaces = true
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.ShowSpaces
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowTabs" />: tabs shown in the editor come back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void ShowTabs_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.ShowTabsProperty, true);

		// Assert
		viewModel.Editor.ShowTabs
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ShowTabs" />: the tabs of the text are shown in the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowTabs_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				ShowTabs = true
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.ShowTabs
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.SplitShare" />: a share of the upper half changed in the editor comes back to the view
	/// model.
	/// </summary>
	[AvaloniaTest]
	public void SplitShare_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.SplitShareProperty, 0.3);

		// Assert
		viewModel.Editor.SplitShare
			.Should()
			.Be(0.3);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.SplitShare" />: the first split of a new tab divides the editor in the middle.
	/// </summary>
	[AvaloniaTest]
	public void SplitShare_Of_A_New_Tab_Divides_The_Editor_In_The_Middle()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				IsSplit = true
			}
		};

		using NotepadTabView sut = new(viewModel);

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		SplitDocumentEditor editor = sut
			.Editor
			.GetControl<SplitDocumentEditor>("Editor");

		double upperHeight = editor
			.PrimaryEditor
			.Bounds
			.Height;

		(upperHeight / (upperHeight + editor.FindSecondaryEditor()!.Bounds.Height))
			.Should()
			.BeApproximately(0.5, 0.01);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.SplitShare" />: the share of the upper half of the tab reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void SplitShare_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				SplitShare = 0.3
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.SplitShare
			.Should()
			.Be(0.3);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.SyntaxLanguage" />: a language chosen in the editor comes back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void SyntaxLanguage_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.SyntaxLanguageProperty, PowerShellLanguage);

		// Assert
		viewModel.Editor.SyntaxLanguage
			.Should()
			.Be(PowerShellLanguage);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.SyntaxLanguage" />: the language of the tab reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void SyntaxLanguage_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				SyntaxLanguage = PowerShellLanguage
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.SyntaxLanguage
			.Should()
			.Be(PowerShellLanguage);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.UnreadableEncodings" />: the encodings that cannot read the text reach the editor,
	/// here UTF-16 for an odd number of bytes.
	/// </summary>
	[AvaloniaTest]
	public void UnreadableEncodings_Reach_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		viewModel.Editor.Document.AsTextDocument().Text = "Hi!";

		viewModel
			.Editor
			.FindUnreadableEncodings();

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.UnreadableEncodings
			.Should()
			.Contain(Encoding.Unicode.WebName);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ViewState" />: the caret, the selection and the scroll position reported by the editor
	/// come back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Follows_The_Editor()
	{
		// Arrange
		DocumentViewState state = new()
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = 0.0,
				Y = 100.0
			},
			SelectionLength = 4,
			SelectionStart = 20
		};

		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.ViewStateProperty, state);

		// Assert
		viewModel.Editor.ViewState
			.Should()
			.Be(state);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.ViewState" />: the caret, the selection and the scroll position of the tab reach the
	/// editor.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Reaches_The_Editor()
	{
		// Arrange
		DocumentViewState state = new()
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = 0.0,
				Y = 100.0
			},
			SelectionLength = 4,
			SelectionStart = 20
		};

		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				ViewState = state
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.ViewState
			.Should()
			.Be(state);
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.WordWrap" />: long lines wrapped in the editor come back to the view model.
	/// </summary>
	[AvaloniaTest]
	public void WordWrap_Follows_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes");

		using NotepadTabView sut = new(viewModel);

		// Act
		sut
			.Editor
			.SetCurrentValue(DocumentEditorView.WordWrapProperty, true);

		// Assert
		viewModel.Editor.WordWrap
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorViewModel.WordWrap" />: the long lines of the tab are wrapped in the editor.
	/// </summary>
	[AvaloniaTest]
	public void WordWrap_Reaches_The_Editor()
	{
		// Arrange
		NotepadTabViewModel viewModel = new(new AvaloniaDocumentText(), "notes.txt", "notes")
		{
			Editor =
			{
				WordWrap = true
			}
		};

		// Act
		using NotepadTabView sut = new(viewModel);

		// Assert
		sut.Editor.WordWrap
			.Should()
			.BeTrue();
	}
	#endregion
}
