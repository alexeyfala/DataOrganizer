using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Folding;
using AvaloniaEdit.Rendering;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Enums;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.TextProcessing.Helpers;
using DataOrganizer.UI.Behaviors.Text;
using DataOrganizer.UI.Controls;
using DataOrganizer.UI.Controls.Text;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Messages.Documents;
using DataOrganizer.UI.Services;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.Views;
using Microsoft.Extensions.Time.Testing;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Subjects;
using System.Windows.Input;

namespace DataOrganizer.UI.UnitTests.Views;

/// <summary>
/// Tests of <see cref="DocumentEditorView" /> type.
/// </summary>
[TestFixture]
internal sealed class DocumentEditorViewTests
{
	#region Data
	/// <summary>
	/// Name of the status bar block with the caret position in the markup.
	/// </summary>
	private const string CaretBlockName = "CaretBlock";

	/// <summary>
	/// Name of the list of the items of a status bar block in the markup.
	/// </summary>
	private const string ChoicesListName = "ChoicesList";

	/// <summary>
	/// Name of the button of a status bar block that opens its list in the markup.
	/// </summary>
	private const string CurrentChoiceName = "CurrentChoice";

	/// <summary>
	/// Name of the editor with the halves in the markup.
	/// </summary>
	private const string EditorName = "Editor";

	/// <summary>
	/// Name of the status bar block with the encoding of the text in the markup.
	/// </summary>
	private const string EncodingBlockName = "EncodingBlock";

	/// <summary>
	/// A block of PowerShell whose braces stand on lines of their own, which folds from its first line to its last.
	/// </summary>
	private const string FoldedText = "if ($value)\n{\n    Write-Host 'Text'\n}";

	/// <summary>
	/// Name of the status bar block with the language of the text in the markup.
	/// </summary>
	private const string LanguageBlockName = "LanguageBlock";

	/// <summary>
	/// Name of the status bar block with the length of the text in the markup.
	/// </summary>
	private const string LengthBlockName = "LengthBlock";

	/// <summary>
	/// Name of the status bar block with the line endings of the text in the markup.
	/// </summary>
	private const string LineEndingBlockName = "LineEndingBlock";

	/// <summary>
	/// Name of the separator on the left of the status bar block with the line endings in the markup.
	/// </summary>
	private const string LineEndingSeparatorName = "LineEndingSeparator";

	/// <summary>
	/// Language of <see cref="PowerShellText" />.
	/// </summary>
	private const string PowerShellLanguage = "powershell";

	/// <summary>
	/// A line of PowerShell.
	/// </summary>
	private const string PowerShellText = "if ($value) { Write-Host 'Text' }";

	/// <summary>
	/// Name of the scroll viewer in the template of the text editor.
	/// </summary>
	private const string ScrollViewerName = "PART_ScrollViewer";

	/// <summary>
	/// Name of the panel with the buttons of the control in the toolbar in the markup.
	/// </summary>
	private const string ToolBarName = "ToolBar";

	/// <summary>
	/// Time longer than the pause before the first focus of the text and than the one after which a change of the view
	/// is reported.
	/// </summary>
	private static readonly TimeSpan PastThePause = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SplitDocumentEditor.ActiveEditor" />: every command of the context menu acts on the active half.
	/// </summary>
	[AvaloniaTest]
	public void ActiveEditor_Reaches_The_Context_Menu()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		DocumentTextEditor splitEditor = editor.FindSecondaryEditor()!;

		// Act
		splitEditor
			.TextArea
			.Focus();

		// Assert
		ICommand?[] commands = GetFlyoutCommands(editor.ContextFlyout, editor);

		commands
			.Should()
			.NotBeEmpty()
			.And
			.BeSubsetOf(GetCommands(splitEditor));
	}

	/// <summary>
	/// <see cref="SplitDocumentEditor.ActiveEditor" />: the status bar shows the caret of the active half.
	/// </summary>
	[AvaloniaTest]
	public void ActiveEditor_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100),
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		Panel caretBlock = sut.GetControl<Panel>(CaretBlockName);

		editor
			.TextArea
			.Caret
			.Position = new(line: 3, column: 1);

		splitEditor
			.TextArea
			.Caret
			.Position = new(line: 7, column: 5);

		string?[] texts = [.. caretBlock.Children.OfType<TextBlock>().Select(static x => x.Text)];

		// Act
		splitEditor
			.TextArea
			.Focus();

		// Assert
		caretBlock.Children.OfType<TextBlock>().Select(static x => x.Text)
			.Should()
			.NotEqual(texts);
	}

	/// <summary>
	/// <see cref="SplitDocumentEditor.ActiveEditor" />: the scroll buttons of the toolbar act on the active half.
	/// </summary>
	[AvaloniaTest]
	public void ActiveEditor_Reaches_The_Toolbar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		// Act
		splitEditor
			.TextArea
			.Focus();

		// Assert
		ICommand[] commands = [.. sut
			.GetControl<StackPanel>(ToolBarName)
			.GetVisualDescendants()
			.OfType<Button>()
			.Select(static x => x.Command)
			.OfType<ICommand>()];

		commands
			.Should()
			.Equal(splitEditor.ScrollToTopCommand, splitEditor.ScrollToEndCommand);
	}

	/// <summary>
	/// <see cref="SplitDocumentEditor.ActiveEditor" />: the scroll buttons of the toolbar act on the upper half
	/// before any half takes the focus.
	/// </summary>
	[AvaloniaTest]
	public void ActiveEditor_Reaches_The_Toolbar_From_The_Start()
	{
		// Arrange
		DocumentEditorView sut = new();

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		ICommand[] commands = [.. sut
			.GetControl<StackPanel>(ToolBarName)
			.GetVisualDescendants()
			.OfType<Button>()
			.Select(static x => x.Command)
			.OfType<ICommand>()];

		commands
			.Should()
			.Equal(editor.ScrollToTopCommand, editor.ScrollToEndCommand);
	}

	/// <summary>
	/// <see cref="SplitDocumentEditor.ActiveEditor" />: a new active half reports its caret, selection and offset at once.
	/// </summary>
	[AvaloniaTest]
	public void ActiveEditor_Reports_The_View_State_Of_The_New_Half()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		splitEditor.Select(40, 3);

		Vector offset = new(0.0, 700.0);

		GetSplitScrollViewer(sut).Offset = offset;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		splitEditor
			.TextArea
			.Focus();

		// Assert
		sut.ViewState
			.Should()
			.Be(new DocumentViewState
			{
				CaretPosition = new()
				{
					Column = 4,
					Line = 5,
					VisualColumn = 3
				},
				ScrollOffset = new()
				{
					X = offset.X,
					Y = offset.Y
				},
				SelectionLength = 3,
				SelectionStart = 40
			});
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: the reported state is not restored back,
	/// so a later scroll stays where it is.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Does_Not_Scroll_The_View_Back()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		HeadlessWindow.Show(sut);

		ScrollViewer scrollViewer = GetScrollViewer(sut);

		scrollViewer.Offset = new(0.0, 500.0);

		Dispatcher
			.UIThread
			.RunJobs();

		Vector offset = new(0.0, 800.0);

		// Act
		CaptureViewState(sut);

		scrollViewer.Offset = offset;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		scrollViewer.Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: a block that the engine folds by itself, as on a click on its
	/// marker, reaches the view state after a pause, as the engine tells no fold and neither the caret nor the view moves.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Follows_A_Fold_Of_The_Engine_After_A_Pause()
	{
		// Arrange
		FakeTimeProvider time = new();

		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		DocumentViewStateBehavior behavior = GetViewStateBehavior(sut);

		// The markup attached the behavior on the clock of the system, so it attaches again on the clock of the test.
		behavior.Detach();

		behavior.TimeProvider = time;

		behavior.Attach(sut.GetControl<SplitDocumentEditor>(EditorName));

		HeadlessWindow.Show(sut);

		// The state of the first layout is reported before the fold, so that only the fold can report it again.
		time.RunJobsFor(PastThePause);

		FoldingSection block = GetFoldingMargin(sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor)
			.FoldingManager
			.AllFoldings
			.ElementAt(1);

		// Act
		block.IsFolded = true;

		time.RunJobsFor(PastThePause);

		// Assert
		// A local keeps the assertion from being skipped by the null-conditional operator when there is no state.
		int[]? foldedBlocks = sut
			.ViewState?
			.FoldedBlocks;

		foldedBlocks
			.Should()
			.Equal(block.StartOffset);
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: a view state that is still to be restored is not overwritten.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Keeps_A_Pending_View_State()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		HeadlessWindow.Show(sut);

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

		sut.ViewState = state;

		// Act
		CaptureViewState(sut);

		// Assert
		sut.ViewState
			.Should()
			.Be(state);
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: a text with every block folded is kept as no unfolded block,
	/// whatever the number of its blocks.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Reports_Every_Block_Folded_As_No_Unfolded_Block()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		foreach (FoldingSection block in GetFoldingMargin(sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor)
			.FoldingManager
			.AllFoldings)
		{
			block.IsFolded = true;
		}

		// Act
		CaptureViewState(sut);

		// Assert
		// Locals keep the assertions from being skipped by the null-conditional operator when there is no state.
		int[]? foldedBlocks = sut
			.ViewState?
			.FoldedBlocks;

		int[]? unfoldedBlocks = sut
			.ViewState?
			.UnfoldedBlocks;

		foldedBlocks
			.Should()
			.BeNull();

		unfoldedBlocks
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: reports every field of the caret, also at the end of a wrapped
	/// line.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Reports_Every_Field_Of_The_Caret()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new TextDocument(new string('a', 1000)),
			WordWrap = true
		};

		HeadlessWindow.Show(sut);

		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		VisualLine line = editor
			.TextArea
			.TextView
			.GetOrConstructVisualLine(editor.Document.GetLineByNumber(1));

		// The end of the first row of the wrapped line, where the caret may stand before the break
		int column = line.TextLines[0].Length + 1;

		editor
			.TextArea
			.Caret
			.Position = new(line: 1, column: column)
			{
				IsAtEndOfLine = true
			};

		TextViewPosition caret = editor
			.TextArea
			.Caret
			.Position;

		// Act
		CaptureViewState(sut);

		// Assert
		caret.IsAtEndOfLine
			.Should()
			.BeTrue();

		sut.ViewState!.Value.CaretPosition
			.Should()
			.BeEquivalentTo(new
			{
				caret.Column,
				caret.IsAtEndOfLine,
				caret.Line,
				caret.VisualColumn
			});
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: reports the caret, the selection and the offset of the active half.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Reports_The_Active_Half()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		splitEditor
			.TextArea
			.Focus();

		splitEditor.Select(40, 3);

		Vector offset = new(0.0, 700.0);

		GetSplitScrollViewer(sut).Offset = offset;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		CaptureViewState(sut);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DocumentViewState
			{
				CaretPosition = new()
				{
					Column = 4,
					Line = 5,
					VisualColumn = 3
				},
				ScrollOffset = new()
				{
					X = offset.X,
					Y = offset.Y
				},
				SelectionLength = 3,
				SelectionStart = 40
			});
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: reports the caret, the selection and the offset the editor shows.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Reports_The_Caret_The_Selection_And_The_Offset()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		HeadlessWindow.Show(sut);

		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.Select(20, 4);

		Vector offset = new(0.0, 500.0);

		GetScrollViewer(sut).Offset = offset;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		CaptureViewState(sut);

		// Assert
		sut.ViewState
			.Should()
			.Be(new DocumentViewState
			{
				CaretPosition = new()
				{
					Column = 5,
					Line = 3,
					VisualColumn = 4
				},
				ScrollOffset = new()
				{
					X = offset.X,
					Y = offset.Y
				},
				SelectionLength = 4,
				SelectionStart = 20
			});
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.CaptureViewState" />: keeps the folded blocks or the unfolded ones, whichever are fewer.
	/// </summary>
	[AvaloniaTest]
	public void CaptureViewState_Reports_The_Fewer_Of_The_Folded_And_The_Unfolded_Blocks([Values] bool isMostlyFolded)
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		FoldingSection[] blocks = [.. GetFoldingMargin(sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor)
			.FoldingManager
			.AllFoldings];

		foreach (FoldingSection block in blocks)
		{
			block.IsFolded = isMostlyFolded;
		}

		// One block stands apart from all the others.
		blocks[1].IsFolded = !isMostlyFolded;

		int start = blocks[1].StartOffset;

		// Act
		CaptureViewState(sut);

		// Assert
		DocumentViewState? state = sut.ViewState;

		int[]? kept = isMostlyFolded ? state?.UnfoldedBlocks : state?.FoldedBlocks;

		int[]? left = isMostlyFolded ? state?.FoldedBlocks : state?.UnfoldedBlocks;

		kept
			.Should()
			.Equal(start);

		left
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="Control.ContextFlyout" />: the buttons of the menu check their commands again whenever it opens,
	/// as a selection changed while it was closed tells no command.
	/// </summary>
	[AvaloniaTest]
	public void ContextFlyout_Checks_The_Commands_When_Opened()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 10)
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		FlyoutBase flyout = editor.ContextFlyout!;

		editor
			.PrimaryEditor
			.Select(0, 4);

		flyout.ShowAt(editor);

		Dispatcher
			.UIThread
			.RunJobs();

		flyout.Hide();

		Dispatcher
			.UIThread
			.RunJobs();

		editor
			.PrimaryEditor
			.Select(0, 0);

		// Act
		flyout.ShowAt(editor);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Button copy = ((Control)((Flyout)flyout).Content!)
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => x.Command == editor.PrimaryEditor.CopyCommand);

		copy.IsEffectivelyEnabled
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="Control.ContextFlyout" />: the submenu of the folding opens only while the text of the active half folds.
	/// </summary>
	[AvaloniaTest]
	public void ContextFlyout_Enables_The_Folding_Only_While_The_Text_Folds([Values] bool hasLanguage)
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = new(FoldedText),
			SyntaxLanguage = hasLanguage ? null : PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		FlyoutBase flyout = editor.ContextFlyout!;

		flyout.ShowAt(editor);

		Dispatcher
			.UIThread
			.RunJobs();

		// The submenu is the button whose flyout holds the command of the block at the caret.
		Button folding = ((Control)((Flyout)flyout).Content!)
			.GetLogicalDescendants()
			.OfType<Button>()
			.Single(x => GetFlyoutCommands(x.Flyout, x).Contains(editor.PrimaryEditor.ToggleFoldingCommand));

		// Act
		sut.SyntaxLanguage = hasLanguage ? PowerShellLanguage : null;

		// Assert
		folding.IsEnabled
			.Should()
			.Be(hasLanguage);
	}

	/// <summary>
	/// <see cref="Control.ContextFlyout" />: the menu leaves the line endings to the status bar.
	/// </summary>
	[AvaloniaTest]
	public void ContextFlyout_Leaves_The_Line_Endings_To_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new();

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		GetFlyoutCommands(editor.ContextFlyout, editor)
			.Should()
			.NotContain(editor.PrimaryEditor.ConvertLineEndingsCommand);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ConvertLineEndingsCommand" />: a style taken in the status bar becomes the style of
	/// every line break of the text.
	/// </summary>
	[AvaloniaTest]
	public void ConvertLineEndingsCommand_Brings_Every_Line_Break_To_The_Chosen_Style()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new("A\r\nB\r\nC")
		};

		Window window = HeadlessWindow.Show(sut);

		ChoiceSelector block = sut.GetControl<ChoiceSelector>(LineEndingBlockName);

		Button button = block.GetControl<Button>(CurrentChoiceName);

		button
			.Flyout!
			.ShowAt(button);

		Dispatcher
			.UIThread
			.RunJobs();

		ListBox list = block.GetControl<ListBox>(ChoicesListName);

		SelectorChoice unix = list
			.Items
			.Cast<SelectorChoice>()
			.Single(static x => x.Id == nameof(LineEnding.Lf));

		Point point = window.CenterOf(list.ContainerFromItem(unix)!);

		// Act
		window.Click(point);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.Document!.Text
			.Should()
			.Be("A\nB\nC");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DefaultEncoding" />: the encoding that the text takes by default reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void DefaultEncoding_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			DefaultEncoding = "windows-1251",
			EncodingName = "Windows-1251"
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).DefaultChoice
			.Should()
			.Be("windows-1251");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DefaultSyntaxLanguage" />: the language that the text takes by default reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void DefaultSyntaxLanguage_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			DefaultSyntaxLanguage = PowerShellLanguage
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LanguageBlockName).DefaultChoice
			.Should()
			.Be(PowerShellLanguage);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DefaultSyntaxLanguageMark" />: the mark of the language that the text takes by default
	/// reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void DefaultSyntaxLanguageMark_Reaches_The_Status_Bar()
	{
		// Arrange
		const string mark = "(by extension)";

		DocumentEditorView sut = new()
		{
			DefaultSyntaxLanguageMark = mark
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LanguageBlockName).DefaultMark
			.Should()
			.Be(mark);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.Dispose" />: the highlighting of the editor goes away.
	/// </summary>
	[AvaloniaTest]
	public void Dispose_Removes_The_Highlighting()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new(PowerShellText),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.Dispose();

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor.HasHighlighting()
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DocumentFontSize" />: a notch of the wheel with Ctrl changes the size by one step.
	/// </summary>
	[AvaloniaTest]
	public void DocumentFontSize_Changes_By_One_Step_Per_Ctrl_Wheel_Notch()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100),
			DocumentFontSize = 14.0
		};

		Window window = HeadlessWindow.Show(sut);

		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		// Act
		window.MouseWheel(window.CenterOf(editor), new(0.0, 1.0), RawInputModifiers.Control);

		// Assert
		sut.DocumentFontSize
			.Should()
			.Be(14.5);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.DocumentFontSize" />: a spin of the font size spinner changes the size by one step.
	/// </summary>
	[AvaloniaTest]
	public void DocumentFontSize_Changes_By_One_Step_Per_Spin()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			DocumentFontSize = 14.0
		};

		HeadlessWindow.Show(sut);

		ButtonSpinner spinner = sut
			.GetVisualDescendants()
			.OfType<ButtonSpinner>()
			.Single();

		// Act
		spinner.RaiseEvent(new SpinEventArgs(Spinner.SpinEvent, SpinDirection.Increase));

		// Assert
		sut.DocumentFontSize
			.Should()
			.Be(14.5);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.Encoding" />: an encoding chosen in the status bar becomes the encoding of the text.
	/// </summary>
	[AvaloniaTest]
	public void Encoding_Follows_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Encoding = "windows-1251",
			EncodingName = "Windows-1251"
		};

		HeadlessWindow.Show(sut);

		// Act
		sut
			.GetControl<ChoiceSelector>(EncodingBlockName)
			.SetCurrentValue(ChoiceSelector.SelectedChoiceProperty, "cp866");

		// Assert
		sut.Encoding
			.Should()
			.Be("cp866");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.Encoding" />: the encoding of the text reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void Encoding_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Encoding = "cp866",
			EncodingName = "CP866"
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).SelectedChoice
			.Should()
			.Be("cp866");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.EncodingName" />: the name of the encoding reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void EncodingName_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8-BOM"
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).Caption
			.Should()
			.Be("UTF-8-BOM");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.FindUnreadableEncodingsCommand" />: the command reaches the list of encodings, which
	/// runs it as it opens.
	/// </summary>
	[AvaloniaTest]
	public void FindUnreadableEncodingsCommand_Reaches_The_Status_Bar()
	{
		// Arrange
		RelayCommand command = new(static () => { });

		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8",
			FindUnreadableEncodingsCommand = command
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).FlyoutOpeningCommand
			.Should()
			.BeSameAs(command);
	}

	/// <summary>
	/// <see cref="FoldingMargin" />: the folding markers keep the gray of the line numbers.
	/// </summary>
	[AvaloniaTest]
	public void FoldingMargin_Keeps_The_Gray_Of_The_Line_Numbers()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = new(FoldedText),
			SyntaxLanguage = PowerShellLanguage
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		GetFoldingMargin(editor).FoldingMarkerBrush
			.Should()
			.BeSameAs(editor.LineNumbersForeground);
	}

	/// <summary>
	/// <see cref="FoldingMargin" />: the folding markers have no fill of their own and take the color of the text on hover.
	/// </summary>
	[AvaloniaTest]
	public void FoldingMargin_Takes_The_Fill_And_The_Hover_Of_The_Theme()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = new(FoldedText),
			SyntaxLanguage = PowerShellLanguage
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		FoldingMargin margin = GetFoldingMargin(sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor);

		// Locals keep the assertions from being skipped by the null-conditional operator when a brush is not a color.
		Color? fill = (margin.FoldingMarkerBackgroundBrush as ISolidColorBrush)?.Color;

		Color? hoverFill = (margin.SelectedFoldingMarkerBackgroundBrush as ISolidColorBrush)?.Color;

		fill
			.Should()
			.Be(Colors.Transparent);

		hoverFill
			.Should()
			.Be(Colors.Transparent);

		margin.SelectedFoldingMarkerBrush
			.Should()
			.BeSameAs(sut.FindResource("MaterialBodyBrush"));
	}

	/// <summary>
	/// <see cref="DocumentEditorView.IsReadOnly" />: in read-only mode the line endings cannot be changed in the status
	/// bar.
	/// </summary>
	[AvaloniaTest]
	public void IsReadOnly_Disables_The_Line_Endings([Values] bool isReadOnly)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new("A\r\nB"),
			IsReadOnly = isReadOnly
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LineEndingBlockName).IsEffectivelyEnabled
			.Should()
			.Be(!isReadOnly);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.IsReadOnly" />: the read-only mode reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void IsReadOnly_Reaches_The_Editor([Values] bool isReadOnly)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsReadOnly = isReadOnly
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).IsReadOnly
			.Should()
			.Be(isReadOnly);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.IsSplit" />: the split reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void IsSplit_Reaches_The_Editor([Values] bool isSplit)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = isSplit
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).IsSplit
			.Should()
			.Be(isSplit);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: detaching the control and attaching it again, as a tab switch does,
	/// keeps the selection and the scroll position.
	/// </summary>
	[AvaloniaTest]
	public void Keeps_The_View_When_Attached_Again()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		Window window = HeadlessWindow.Show(sut);

		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.Select(20, 4);

		Vector offset = new(0.0, 500.0);

		GetScrollViewer(sut).Offset = offset;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		window.Content = sut;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.SelectionStart
			.Should()
			.Be(20);

		editor.SelectionLength
			.Should()
			.Be(4);

		GetScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.LanguageChoices" />: the status bar offers plain text first and then every language with
	/// a grammar.
	/// </summary>
	[AvaloniaTest]
	public void LanguageChoices_Offer_Plain_Text_First_And_Then_Every_Language()
	{
		// Arrange
		DocumentEditorView sut = new();

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		string?[] expected = [null, .. SyntaxRegistry.Instance.Languages.Select(static x => x.Id)];

		sut.GetControl<ChoiceSelector>(LanguageBlockName).Choices!.Select(static x => x.Id)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.LineEndingChoices" />: the status bar offers the three line break styles, named as it
	/// names the style of the text.
	/// </summary>
	[AvaloniaTest]
	public void LineEndingChoices_Reach_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new();

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LineEndingBlockName).Choices!.Select(static x => x.Name)
			.Should()
			.Equal(LineEnding.CrLf.ToCaption(), LineEnding.Lf.ToCaption(), LineEnding.Cr.ToCaption());
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior" />: listens to the messages about the bookmarks once the view of its editor stands in a window.
	/// </summary>
	[AvaloniaTest]
	public void OnAttachedToVisualTree_Registers_For_The_Bookmark_Messages()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 10)
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		WeakReferenceMessenger.Default
			.IsRegistered<BookmarksChangedMessage>(GetViewStateBehavior(sut))
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior" />: listens to the messages about the folding once the view of its editor stands in a window.
	/// </summary>
	[AvaloniaTest]
	public void OnAttachedToVisualTree_Registers_For_The_Folding_Messages()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 10)
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		WeakReferenceMessenger.Default
			.IsRegistered<FoldingChangedMessage>(GetViewStateBehavior(sut))
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior" />: stops listening to the messages about the bookmarks when the view of its editor leaves the window.
	/// </summary>
	[AvaloniaTest]
	public void OnDetachedFromVisualTree_Unregisters_From_The_Bookmark_Messages()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 10)
		};

		Window window = HeadlessWindow.Show(sut);

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		WeakReferenceMessenger.Default
			.IsRegistered<BookmarksChangedMessage>(GetViewStateBehavior(sut))
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior" />: stops listening to the messages about the folding when the view of its editor leaves the window.
	/// </summary>
	[AvaloniaTest]
	public void OnDetachedFromVisualTree_Unregisters_From_The_Folding_Messages()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 10)
		};

		Window window = HeadlessWindow.Show(sut);

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		WeakReferenceMessenger.Default
			.IsRegistered<FoldingChangedMessage>(GetViewStateBehavior(sut))
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown again, as by a switch of tabs, the control gives the focus back to the half
	/// that had it.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Gives_The_Focus_Back_To_The_Active_Half()
	{
		// Arrange
		FakeTimeProvider time = new();

		DocumentEditorView sut = new()
		{
			IsSplit = true,
			RunOnce = time.RunOnce
		};

		TabControl tabs = new()
		{
			Items =
			{
				new TabItem
				{
					Content = sut
				},
				new TabItem()
			}
		};

		HeadlessWindow.Show(tabs);

		// The first focus comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		splitEditor
			.TextArea
			.Focus();

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		splitEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown the first time in place of a closed tab that does not hand the focus on, the
	/// control leaves the focus elsewhere in the window.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Leaves_The_Focus_Elsewhere_In_Place_Of_A_Closed_Tab()
	{
		// Arrange
		const string closed = "closed";

		FakeTimeProvider time = new();

		using DocumentEditorView sut = new()
		{
			RunOnce = time.RunOnce
		};

		TextBox outside = new();

		ObservableCollection<string> items = [closed, "shown"];

		HeadlessWindow.Show(new DockPanel
		{
			Children =
			{
				outside,
				new DocumentTabControl
				{
					ContentTemplate = new FuncDataTemplate<string>((x, _) => x == closed ? new Border() : sut),
					HandsFocusOn = false,
					ItemsSource = items
				}
			}
		});

		outside.Focus();

		// Act
		items.Remove(closed);

		time.RunJobsFor(PastThePause);

		// Assert
		outside.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown in place of a closed tab that does not hand the focus on, the control leaves
	/// the focus nowhere.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Leaves_The_Focus_Nowhere_In_Place_Of_A_Closed_Tab([Values] bool isShownAgain)
	{
		// Arrange
		const string closed = "closed";

		FakeTimeProvider time = new();

		using DocumentEditorView sut = new()
		{
			RunOnce = time.RunOnce
		};

		ObservableCollection<string> items = [closed, "shown"];

		DocumentTabControl tabs = new()
		{
			ContentTemplate = new FuncDataTemplate<string>((x, _) => x == closed ? new Border() : sut),
			HandsFocusOn = false,
			ItemsSource = items
		};

		Window window = HeadlessWindow.Show(tabs);

		if (isShownAgain)
		{
			tabs.SelectedIndex = 1;

			// The first focus comes after a pause, which runs out here, so that it cannot come later.
			time.RunJobsFor(PastThePause);

			tabs.SelectedIndex = 0;

			Dispatcher
				.UIThread
				.RunJobs();
		}

		// Act
		items.Remove(closed);

		time.RunJobsFor(PastThePause);

		// Assert
		window.FocusManager.GetFocusedElement()
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown again while the focus is elsewhere in the window, as when a file is closed
	/// from the tree, the control leaves the focus there.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Leaves_The_Focus_Outside_Its_Tabs()
	{
		// Arrange
		FakeTimeProvider time = new();

		DocumentEditorView sut = new()
		{
			RunOnce = time.RunOnce
		};

		TextBox outside = new();

		TabControl tabs = new()
		{
			Items =
			{
				new TabItem
				{
					Content = sut
				},
				new TabItem()
			}
		};

		HeadlessWindow.Show(new DockPanel
		{
			Children =
			{
				outside,
				tabs
			}
		});

		// The first focus comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		outside.Focus();

		// Act
		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		outside.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown again, the control takes the focus into its text even when the tabs move it
	/// to their header after the control is loaded.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Takes_The_Focus_After_The_Tabs_Move_It_To_The_Header()
	{
		// Arrange
		FakeTimeProvider time = new();

		DocumentEditorView sut = new()
		{
			RunOnce = time.RunOnce
		};

		TabItem tab = new()
		{
			Content = sut
		};

		TabControl tabs = new()
		{
			Items =
			{
				tab,
				new TabItem()
			}
		};

		HeadlessWindow.Show(tabs);

		// The first focus comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		tabs.SelectedIndex = 0;

		// Queued after the loading of the control, which the switch has queued already.
		Dispatcher
			.UIThread
			.Post(() => tab.Focus(), DispatcherPriority.Loaded);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: shown again while the header of its tab has the focus, as after a click on it,
	/// the control takes the focus into its text.
	/// </summary>
	[AvaloniaTest]
	public void OnLoaded_Takes_The_Focus_From_The_Header_Of_Its_Tab()
	{
		// Arrange
		FakeTimeProvider time = new();

		DocumentEditorView sut = new()
		{
			RunOnce = time.RunOnce
		};

		TabItem tab = new()
		{
			Content = sut
		};

		TabControl tabs = new()
		{
			Items =
			{
				tab,
				new TabItem()
			}
		};

		HeadlessWindow.Show(tabs);

		// The first focus comes after a pause, which runs out here, so that it cannot come later.
		time.RunJobsFor(PastThePause);

		tabs.SelectedIndex = 1;

		Dispatcher
			.UIThread
			.RunJobs();

		tab.Focus();

		// Act
		tabs.SelectedIndex = 0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor.TextArea.IsFocused
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(BookmarksChangedMessage)" />: the bookmarks of another editor leave the view
	/// state alone.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Ignores_The_Bookmarks_Of_Another_Editor()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		DocumentViewStateBehavior behavior = GetViewStateBehavior(sut);

		// The markup attached the behavior on the clock of the system, so it attaches again on a clock that stands still,
		// and the pause after the layout of the view never runs out.
		behavior.Detach();

		behavior.TimeProvider = new FakeTimeProvider();

		behavior.Attach(sut.GetControl<SplitDocumentEditor>(EditorName));

		HeadlessWindow.Show(sut);

		using DocumentTextEditor other = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		// Act
		other
			.Bookmarks
			.Toggle(3);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(FoldingChangedMessage)" />: the folding of another editor leaves the view state
	/// alone.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Ignores_The_Folding_Of_Another_Editor()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		DocumentViewStateBehavior behavior = GetViewStateBehavior(sut);

		// The markup attached the behavior on the clock of the system, so it attaches again on a clock that stands still,
		// and the pause after the layout of the view never runs out.
		behavior.Detach();

		behavior.TimeProvider = new FakeTimeProvider();

		behavior.Attach(sut.GetControl<SplitDocumentEditor>(EditorName));

		HeadlessWindow.Show(sut);

		using DocumentTextEditor other = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		// Act
		other
			.FoldAllCommand
			.Execute(null);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(FoldingChangedMessage)" />: the folding of the inactive half leaves the view
	/// state alone, as each half folds on its own and the state is that of the active one.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Ignores_The_Folding_Of_The_Inactive_Half()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			IsSplit = true,
			SyntaxLanguage = PowerShellLanguage
		};

		DocumentViewStateBehavior behavior = GetViewStateBehavior(sut);

		// The markup attached the behavior on the clock of the system, so it attaches again on a clock that stands still,
		// and the pause after the layout of the view never runs out.
		behavior.Detach();

		behavior.TimeProvider = new FakeTimeProvider();

		behavior.Attach(sut.GetControl<SplitDocumentEditor>(EditorName));

		HeadlessWindow.Show(sut);

		// Act
		sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!
			.FoldAllCommand
			.Execute(null);

		// Assert
		sut.ViewState
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(BookmarksChangedMessage)" />: a change of the bookmarks reaches the view state
	/// at once, as a click on the bookmark margin moves neither the caret nor the view.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Reports_The_Bookmarks_At_Once()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		// Act
		editor
			.Bookmarks
			.Toggle(3);

		// Assert
		// A local keeps the assertion from being skipped by the null-conditional operator when there is no state.
		int[]? bookmarks = sut
			.ViewState?
			.Bookmarks;

		bookmarks
			.Should()
			.Equal(3);
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(BookmarksChangedMessage)" />: a bookmark set in the lower half reaches the view
	/// state too, as both halves share the bookmarks of the document.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Reports_The_Bookmarks_Of_The_Lower_Half()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100),
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor splitEditor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!;

		// Act
		splitEditor
			.Bookmarks
			.Toggle(3);

		// Assert
		int[]? bookmarks = sut
			.ViewState?
			.Bookmarks;

		bookmarks
			.Should()
			.Equal(3);
	}

	/// <summary>
	/// <see cref="DocumentViewStateBehavior.Receive(FoldingChangedMessage)" />: a fold by a command reaches the view state at once,
	/// as it may fold only blocks out of view, which the view does not draw anew.
	/// </summary>
	[AvaloniaTest]
	public void Receive_Reports_The_Folding_At_Once()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		// Act
		sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor
			.FoldAllCommand
			.Execute(null);

		// Assert
		int[]? unfoldedBlocks = sut
			.ViewState?
			.UnfoldedBlocks;

		unfoldedBlocks
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowEndOfLine" />:the glyphs of line endings reach the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowEndOfLine_Reaches_The_Editor([Values] bool isShown)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			ShowEndOfLine = isShown
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).ShowEndOfLine
			.Should()
			.Be(isShown);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowPlaceSignal" />: a file opened at a place gets its bookmarks back, and its view shows the
	/// place rather than the restored offset.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlaceSignal_Comes_After_The_Restored_View_State()
	{
		// Arrange
		using Subject<TextPlace> signal = new();

		DocumentEditorView sut = new()
		{
			ShowPlaceSignal = signal
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.Document = TextDocumentFactory.CreateDocument(lineCount: 1000);

		sut.ViewState = new DocumentViewState
		{
			Bookmarks = [3],
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = 0.0,
				Y = 500.0
			},
			SelectionLength = 2,
			SelectionStart = 0
		};

		signal.OnNext(new(5000, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.SelectionStart
			.Should()
			.Be(5000);

		editor.GetScrollViewer().Offset.Y
			.Should()
			.BeGreaterThan(5000.0);

		editor.Bookmarks.GetLines()
			.Should()
			.Equal(3);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowPlaceSignal" />: a match opened again comes to the middle of the view over the folded
	/// blocks that the file gets back with it.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlaceSignal_Finds_The_Middle_Over_The_Restored_Folded_Blocks()
	{
		// Arrange
		using Subject<TextPlace> signal = new();

		using DocumentEditorView sut = new()
		{
			ShowPlaceSignal = signal,
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		Caret caret = editor
			.TextArea
			.Caret;

		// The input method of Windows asks for the caret at each move, which builds the line of the caret at once.
		caret.PositionChanged += (_, _) => _ = caret.CalculateCaretRectangle();

		TextDocument document = TextDocumentFactory.CreateBlockDocument(blockCount: 200);

		DocumentLine line = document.GetLineByNumber(100);

		TextPlace place = new(line.Offset + 4, 3);

		// Act
		sut.Document = document;

		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = line.LineNumber,
				VisualColumn = -1
			},
			// The ends of the first lines of two blocks.
			FoldedBlocks = [10, 47],
			ScrollOffset = default,
			// The match was selected when the file closed, so its line is built before the blocks above it fold.
			SelectionLength = place.Length,
			SelectionStart = place.Start
		};

		signal.OnNext(place);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextView textView = editor
			.TextArea
			.TextView;

		double middle = textView
			.GetVisualPosition(new(line.LineNumber, column: 1), VisualYPosition.LineMiddle)
			.Y;

		(middle - textView.VerticalOffset)
			.Should()
			.BeApproximately(editor.ViewportHeight / 2.0, 1.0);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowPlaceSignal" />: only the active half of a split text shows the place.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlaceSignal_Moves_Only_The_Active_Half()
	{
		// Arrange
		using Subject<TextPlace> signal = new();

		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			IsSplit = true,
			ShowPlaceSignal = signal
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		editor
			.FindSecondaryEditor()!
			.TextArea
			.Focus();

		// Act
		signal.OnNext(new(5000, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.FindSecondaryEditor()!.SelectionStart
			.Should()
			.Be(5000);

		GetScrollViewer(sut).Offset.Y
			.Should()
			.Be(0.0);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowPlaceSignal" />: a text out of the window, as in a tab out of sight, shows the place once
	/// it is back.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlaceSignal_Out_Of_The_Window_Is_Shown_Once_Back()
	{
		// Arrange
		using Subject<TextPlace> signal = new();

		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			ShowPlaceSignal = signal
		};

		Window window = HeadlessWindow.Show(sut);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		signal.OnNext(new(5000, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Content = sut;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		GetScrollViewer(sut).Offset.Y
			.Should()
			.BeGreaterThan(5000.0);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowPlaceSignal" />: the same place comes back after the view has been scrolled away.
	/// </summary>
	[AvaloniaTest]
	public void ShowPlaceSignal_Shows_The_Same_Place_Again()
	{
		// Arrange
		using Subject<TextPlace> signal = new();

		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			ShowPlaceSignal = signal
		};

		HeadlessWindow.Show(sut);

		signal.OnNext(new(5000, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		ScrollViewer scrollViewer = GetScrollViewer(sut);

		Vector shown = scrollViewer.Offset;

		scrollViewer.Offset = default;

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		signal.OnNext(new(5000, 4));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		scrollViewer.Offset
			.Should()
			.Be(shown);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowSpaces" />: the glyphs of spaces reach the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowSpaces_Reaches_The_Editor([Values] bool isShown)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			ShowSpaces = isShown
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).ShowSpaces
			.Should()
			.Be(isShown);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ShowTabs" />: the glyphs of tabs reach the editor.
	/// </summary>
	[AvaloniaTest]
	public void ShowTabs_Reaches_The_Editor([Values] bool isShown)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			ShowTabs = isShown
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).ShowTabs
			.Should()
			.Be(isShown);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.SplitShare" />: a drag of the splitter comes back from the editor.
	/// </summary>
	[AvaloniaTest]
	public void SplitShare_Follows_A_Drag_Of_The_Splitter()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true
		};

		Window window = HeadlessWindow.Show(sut);

		Point start = window.CenterOf(sut.GetVisualDescendants().OfType<GridSplitter>().Single());

		Point end = start.WithY(start.Y + 100.0);

		// Act
		window.MouseDown(start, MouseButton.Left);

		window.MouseMove(end);

		window.MouseUp(end, MouseButton.Left);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.SplitShare
			.Should()
			.BeGreaterThan(0.5);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.SplitShare" />: the share of the upper half reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void SplitShare_Reaches_The_Editor()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true,
			SplitShare = 0.25
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).SplitShare
			.Should()
			.Be(0.25);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: in a window too narrow for the numbers of the caret, the number that is cut
	/// ends with an ellipsis.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Ends_A_Cut_Number_With_An_Ellipsis()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new(PowerShellText)
		};

		Window window = HeadlessWindow.Show(sut);

		Panel block = sut.GetControl<Panel>(CaretBlockName);

		Control slot = (Control)block.Parent!;

		// Act
		// The blocks on the right keep their widths, and the block of the caret gets half of its own.
		window.Width = sut.Bounds.Width - slot.Bounds.Right + (slot.Bounds.Width / 2.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		block.Children.OfType<TextBlock>().Select(static x => x.TextLayout.TextLines[0].HasCollapsed)
			.Should()
			.Contain(true);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: in a window too narrow for the status bar the block on the right edge stays whole
	/// and in view, while the blocks on the left give way.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Keeps_The_Encoding_Whole_In_A_Narrow_Window()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8"
		};

		Window window = HeadlessWindow.Show(sut);

		ChoiceSelector block = sut.GetControl<ChoiceSelector>(EncodingBlockName);

		double width = block
			.Bounds
			.Width;

		// Act
		window.Width = 400.0;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		block.Bounds.Width
			.Should()
			.Be(width);

		double? right = block
			.TranslatePoint(new(width, 0.0), sut)?
			.X;

		right
			.Should()
			.BeLessThanOrEqualTo(sut.Bounds.Width);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: numbers that change as the encoding block appears, as on loading a file, are
	/// shown whole rather than cut to the widths of the old ones.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Keeps_The_Numbers_Whole_When_The_Encoding_Block_Appears()
	{
		// Arrange
		string text = string.Join("\n", Enumerable.Repeat(PowerShellText, 12));

		DocumentEditorView sut = new()
		{
			Document = new(string.Empty)
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		// Act
		sut.Document = new(text);

		// The caret at the end of the text widens the numbers of the caret block as well.
		editor.PrimaryEditor.CaretOffset = text.Length;

		sut.EncodingName = "UTF-8";

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		Control[] numbers =
		[
			.. sut.GetControl<Panel>(CaretBlockName).Children,
			.. sut.GetControl<Panel>(LengthBlockName).Children
		];

		numbers.Select(x => x.Bounds.Width)
			.Should()
			.Equal(numbers.Select(x => x.DesiredSize.Width));
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the status bar offers every encoding that a text can be read in.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Offers_Every_Encoding()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8"
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).Choices
			.Should()
			.BeSameAs(FileTextCodec.EncodingChoices);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the status bar shows the encoding only when one is given.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Shows_The_Encoding_Only_When_It_Is_Given([Values] bool isGiven)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			EncodingName = isGiven ? "UTF-8" : null
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).IsVisible
			.Should()
			.Be(isGiven);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the status bar names the line break style of the text and selects it in its
	/// list.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Shows_The_Line_Endings()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new("A\nB")
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		ChoiceSelector block = sut.GetControl<ChoiceSelector>(LineEndingBlockName);

		block.Caption
			.Should()
			.Be(LineEnding.Lf.ToCaption());

		block.SelectedChoice
			.Should()
			.Be(nameof(LineEnding.Lf));
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the block of the line endings shows only in a text with line breaks, together
	/// with its separator.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Shows_The_Line_Endings_Only_With_Line_Breaks([Values] bool hasLineBreaks)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new(hasLineBreaks ? "A\r\nB" : "One line")
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LineEndingBlockName).IsVisible
			.Should()
			.Be(hasLineBreaks);

		sut.GetControl<Panel>(LineEndingSeparatorName).IsVisible
			.Should()
			.Be(hasLineBreaks);
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the block of the line endings shows its tip while it is disabled in read-only
	/// mode.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Shows_The_Tip_Of_The_Disabled_Line_Endings()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new("A\r\nB"),
			IsReadOnly = true
		};

		Window window = HeadlessWindow.Show(sut);

		ChoiceSelector block = sut.GetControl<ChoiceSelector>(LineEndingBlockName);

		// The tip opens at once rather than after the delay of the theme.
		ToolTip.SetShowDelay(block, 0);

		// Act
		window.MouseMove(window.CenterOf(block));

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		block.IsEffectivelyEnabled
			.Should()
			.BeFalse();

		ToolTip.GetIsOpen(block)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DocumentEditorView" />: the status bar tells why an encoding cannot be chosen, while the languages can
	/// all be chosen.
	/// </summary>
	[AvaloniaTest]
	public void StatusBar_Tells_Why_An_Encoding_Cannot_Be_Chosen()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8"
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).UnavailableTip
			.Should()
			.NotBeNullOrEmpty();

		sut.GetControl<ChoiceSelector>(LanguageBlockName).UnavailableTip
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DocumentEditorView.SyntaxLanguage" />: a language chosen in the status bar becomes the language of the text.
	/// </summary>
	[AvaloniaTest]
	public void SyntaxLanguage_Follows_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		// Act
		sut
			.GetControl<ChoiceSelector>(LanguageBlockName)
			.SetCurrentValue(ChoiceSelector.SelectedChoiceProperty, "bat");

		// Assert
		sut.SyntaxLanguage
			.Should()
			.Be("bat");
	}

	/// <summary>
	/// <see cref="DocumentEditorView.SyntaxLanguage" />: the language of the text reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void SyntaxLanguage_Reaches_The_Editor()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			SyntaxLanguage = PowerShellLanguage
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).SyntaxLanguage
			.Should()
			.Be(PowerShellLanguage);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.SyntaxLanguage" />: the language of the text reaches the status bar.
	/// </summary>
	[AvaloniaTest]
	public void SyntaxLanguage_Reaches_The_Status_Bar()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			SyntaxLanguage = PowerShellLanguage
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(LanguageBlockName).SelectedChoice
			.Should()
			.Be(PowerShellLanguage);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ToolBarContent" />: the content placed in the toolbar keeps the data context of the control.
	/// </summary>
	[AvaloniaTest]
	public void ToolBarContent_Keeps_The_Data_Context_Of_The_Control()
	{
		// Arrange
		object dataContext = new();

		Button button = new();

		DocumentEditorView sut = new()
		{
			DataContext = dataContext,
			ToolBarContent = button
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		button.DataContext
			.Should()
			.BeSameAs(dataContext);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.UnreadableEncodings" />: the encodings that cannot read the text reach the status
	/// bar.
	/// </summary>
	[AvaloniaTest]
	public void UnreadableEncodings_Reach_The_Status_Bar()
	{
		// Arrange
		string[] unreadable = ["utf-32"];

		DocumentEditorView sut = new()
		{
			EncodingName = "UTF-8",
			UnreadableEncodings = unreadable
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<ChoiceSelector>(EncodingBlockName).UnavailableChoices
			.Should()
			.BeSameAs(unreadable);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a caret and a scroll offset before the start of the document, as a file
	/// edited by hand may hold, are brought to its start.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Clamps_A_Caret_And_An_Offset_Before_The_Document()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = -3,
				Line = -5,
				VisualColumn = -7
			},
			ScrollOffset = new()
			{
				X = -100.0,
				Y = -100.0
			},
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.TextArea.Caret.Line
			.Should()
			.Be(1);

		editor.TextArea.Caret.Column
			.Should()
			.Be(1);

		GetScrollViewer(sut).Offset
			.Should()
			.Be(default(Vector));
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a selection and a caret beyond the document are brought inside it.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Clamps_A_Selection_Beyond_The_Document()
	{
		// Arrange
		TextDocument document = TextDocumentFactory.CreateDocument(lineCount: 10);

		DocumentEditorView sut = new()
		{
			Document = document
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 40,
				Line = 500,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = 0.0,
				Y = 100000.0
			},
			SelectionLength = 50,
			SelectionStart = 80
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.SelectionStart
			.Should()
			.Be(80);

		editor.SelectionLength
			.Should()
			.Be(document.TextLength - 80);

		editor.TextArea.Caret.Line
			.Should()
			.Be(document.LineCount);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: once a state set from outside is restored, the state follows the editor
	/// again.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Follows_The_Editor_Once_Restored()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		HeadlessWindow.Show(sut);

		sut.ViewState = new DocumentViewState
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
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		GetScrollViewer(sut).Offset = new(0.0, 500.0);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		CaptureViewState(sut);

		// Assert
		double? offset = sut
			.ViewState?
			.ScrollOffset
			.Y;

		offset
			.Should()
			.Be(500.0);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a document set right after the state is the one it is restored on,
	/// not the one it would have been lost with.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Is_Restored_On_A_Document_Set_After_It()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new()
		};

		HeadlessWindow.Show(sut);

		Vector offset = new(0.0, 500.0);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = offset.X,
				Y = offset.Y
			},
			SelectionLength = 4,
			SelectionStart = 20
		};

		sut.Document = TextDocumentFactory.CreateDocument(lineCount: 1000);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.SelectionStart
			.Should()
			.Be(20);

		editor.SelectionLength
			.Should()
			.Be(4);

		GetScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a block folded over the caret, as a click on its marker leaves it, stays
	/// folded, as the caret goes in before the block folds.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Keeps_A_Block_Folded_Over_The_Caret()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		int start = editor.GetBlockStarts(isFolded: false)[0];

		// Act
		// The caret inside the first block, which folds from the end of line 1 to the end of line 4.
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 3,
				Line = 3,
				VisualColumn = -1
			},
			FoldedBlocks = [start],
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.GetBlockStarts(isFolded: true)
			.Should()
			.Equal(start);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: restores the bookmarks.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Bookmarks()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = new DocumentViewState
		{
			Bookmarks = [2, 4],
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).PrimaryEditor.Bookmarks.GetLines()
			.Should()
			.Equal(2, 4);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: the restored bookmarks show in the lower half as well.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Bookmarks_Into_The_Lower_Half()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100),
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = new DocumentViewState
		{
			Bookmarks = [2, 4],
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).FindSecondaryEditor()!.Bookmarks.GetLines()
			.Should()
			.Equal(2, 4);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: restores the caret at the end of a wrapped line, before the break.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Caret_At_The_End_Of_A_Wrapped_Line()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = new TextDocument(new string('a', 1000)),
			WordWrap = true
		};

		HeadlessWindow.Show(sut);

		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		VisualLine line = editor
			.TextArea
			.TextView
			.GetOrConstructVisualLine(editor.Document.GetLineByNumber(1));

		// The end of the first row of the wrapped line, where the caret may stand before the break
		int column = line.TextLines[0].Length + 1;

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = column,
				IsAtEndOfLine = true,
				Line = 1,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.TextArea.Caret.Position
			.Should()
			.BeEquivalentTo(new
			{
				Column = column,
				IsAtEndOfLine = true,
				Line = 1
			});
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: restores the folded blocks, and the other blocks stay unfolded.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Folded_Blocks()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		int[] starts = editor.GetBlockStarts(isFolded: false);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			FoldedBlocks = [starts[1], starts[3]],
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.GetBlockStarts(isFolded: true)
			.Should()
			.Equal(starts[1], starts[3]);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: the restored folded blocks fold in the lower half as well.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Folded_Blocks_Into_The_Lower_Half()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			IsSplit = true,
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		int start = editor
			.PrimaryEditor
			.GetBlockStarts(isFolded: false)[1];

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			FoldedBlocks = [start],
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.FindSecondaryEditor()!.GetBlockStarts(isFolded: true)
			.Should()
			.Equal(start);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: the offset is restored, and the caret line does not scroll it away.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Offset_Instead_Of_The_Caret_Line()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		HeadlessWindow.Show(sut);

		Vector offset = new(0.0, 500.0);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 900,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = offset.X,
				Y = offset.Y
			},
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		GetScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a split that came before the document, as on a new opening of the file,
	/// opens the lower half at the restored offset too.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Offset_Into_The_Lower_Half()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		Vector offset = new(0.0, 500.0);

		// Act
		sut.Document = TextDocumentFactory.CreateDocument(lineCount: 1000);

		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 30,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = offset.X,
				Y = offset.Y
			},
			SelectionLength = 0,
			SelectionStart = 0
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		GetSplitScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a file opened again shows the lines at the top that it showed, although
	/// the folded blocks change the height of the text that the offset is measured over.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Place_Over_The_Folded_Blocks()
	{
		// Arrange
		using DocumentEditorView source = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 200),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(source);

		DocumentTextEditor sourceEditor = source
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		sourceEditor
			.FoldAllCommand
			.Execute(null);

		GetScrollViewer(source).Offset = new(0.0, 1000.0);

		Dispatcher
			.UIThread
			.RunJobs();

		CaptureViewState(source);

		using DocumentEditorView sut = new()
		{
			Document = new(source.Document!.Text),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = source.ViewState;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		int[] shownLines = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor
			.GetShownLines(count: 5);

		shownLines
			.Should()
			.Equal(sourceEditor.GetShownLines(count: 5));

		// Every block is folded, so only the first line of each block shows.
		shownLines
			.Should()
			.OnlyContain(static x => x % 4 == 1);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: restores the selection and the caret.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Selection_And_The_Caret()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 100)
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 4,
			SelectionStart = 20
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		TextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		editor.SelectionStart
			.Should()
			.Be(20);

		editor.SelectionLength
			.Should()
			.Be(4);

		editor.TextArea.Caret.Location
			.Should()
			.Be(new TextLocation(3, 1));
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a split that came before the document, as on a new opening of the file,
	/// restores the selection into the upper half only, while the lower one opens at the caret without it.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Selection_Into_The_Upper_Half_Only()
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			IsSplit = true
		};

		HeadlessWindow.Show(sut);

		// Act
		sut.Document = TextDocumentFactory.CreateDocument(lineCount: 100);

		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 4,
			SelectionStart = 20
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		SplitDocumentEditor editor = sut.GetControl<SplitDocumentEditor>(EditorName);

		DocumentTextEditor secondaryEditor = editor.FindSecondaryEditor()!;

		editor.PrimaryEditor.SelectionLength
			.Should()
			.Be(4);

		secondaryEditor.SelectionLength
			.Should()
			.Be(0);

		secondaryEditor.TextArea.Caret.Location
			.Should()
			.Be(new TextLocation(3, 1));
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: restores the unfolded blocks, and every other block folds.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Restores_The_Unfolded_Blocks()
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		int start = editor.GetBlockStarts(isFolded: false)[1];

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0,
			UnfoldedBlocks = [start]
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		editor.GetBlockStarts(isFolded: false)
			.Should()
			.Equal(start);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a value set before the control is loaded is restored once it is.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Set_Before_Loading_Is_Restored_Once_Loaded()
	{
		// Arrange
		Vector offset = new(0.0, 500.0);

		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000),
			ViewState = new DocumentViewState
			{
				CaretPosition = new()
				{
					Column = 1,
					Line = 3,
					VisualColumn = -1
				},
				ScrollOffset = new()
				{
					X = offset.X,
					Y = offset.Y
				},
				SelectionLength = 4,
				SelectionStart = 20
			}
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		GetScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: a value set while the control is out of the window waits and is
	/// restored once the control is back.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Set_Out_Of_The_Window_Is_Restored_Once_Back()
	{
		// Arrange
		Vector offset = new(0.0, 500.0);

		DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateDocument(lineCount: 1000)
		};

		Window window = HeadlessWindow.Show(sut);

		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 3,
				VisualColumn = -1
			},
			ScrollOffset = new()
			{
				X = offset.X,
				Y = offset.Y
			},
			SelectionLength = 4,
			SelectionStart = 20
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		window.Content = sut;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		GetScrollViewer(sut).Offset
			.Should()
			.Be(offset);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.ViewState" />: offsets where no block starts, as an outdated state may hold, fold
	/// nothing, and the text shows every line that no restored block hides.
	/// </summary>
	[AvaloniaTest]
	public void ViewState_Shows_The_Text_Over_Blocks_That_Are_Not_There([Values] bool isMostlyFolded)
	{
		// Arrange
		using DocumentEditorView sut = new()
		{
			Document = TextDocumentFactory.CreateBlockDocument(blockCount: 10),
			SyntaxLanguage = PowerShellLanguage
		};

		HeadlessWindow.Show(sut);

		DocumentTextEditor editor = sut
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor;

		int length = editor
			.Document
			.TextLength;

		// The second block, which holds lines 5 to 8, among offsets where no block starts.
		int[] blocks =
		[
			int.MinValue,
			-1,
			0,
			3,
			editor.GetBlockStarts(isFolded: false)[1],
			length,
			length + 1,
			int.MaxValue
		];

		// Act
		sut.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 1,
				Line = 1,
				VisualColumn = -1
			},
			FoldedBlocks = isMostlyFolded ? null : blocks,
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0,
			UnfoldedBlocks = isMostlyFolded ? blocks : null
		};

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		// Either every block but the second one folds, or the second one alone.
		editor.GetShownLines(count: 7)
			.Should()
			.Equal(isMostlyFolded ? [1, 5, 6, 7, 8, 9, 13] : [1, 2, 3, 4, 5, 9, 10]);
	}

	/// <summary>
	/// <see cref="DocumentEditorView.WordWrap" />: the wrapping of long lines reaches the editor.
	/// </summary>
	[AvaloniaTest]
	public void WordWrap_Reaches_The_Editor([Values] bool isWrapped)
	{
		// Arrange
		DocumentEditorView sut = new()
		{
			WordWrap = isWrapped
		};

		// Act
		HeadlessWindow.Show(sut);

		// Assert
		sut.GetControl<SplitDocumentEditor>(EditorName).WordWrap
			.Should()
			.Be(isWrapped);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reports the view state of a view at once, through the behavior of its editor.
	/// </summary>
	private static void CaptureViewState(DocumentEditorView view) => GetViewStateBehavior(view).CaptureViewState();

	/// <summary>
	/// Returns the commands of a text editor.
	/// </summary>
	private static ICommand[] GetCommands(TextEditor editor)
	{
		return [.. editor
			.GetType()
			.GetProperties()
			.Where(static x => typeof(ICommand).IsAssignableFrom(x.PropertyType))
			.Select(x => (ICommand)x.GetValue(editor)!)];
	}

	/// <summary>
	/// Opens a flyout at its target and returns the commands of its buttons that open no flyout, with those of the flyouts
	/// the others open.
	/// </summary>
	private static ICommand?[] GetFlyoutCommands(FlyoutBase? flyout, Control target)
	{
		flyout?.ShowAt(target);

		Dispatcher
			.UIThread
			.RunJobs();

		if (flyout is not Flyout { Content: Control content })
		{
			return [];
		}

		return [.. content
			.GetLogicalDescendants()
			.OfType<Button>()
			.SelectMany(static x => x.Flyout is null ? [x.Command] : GetFlyoutCommands(x.Flyout, x))];
	}

	/// <summary>
	/// Returns the margin of the folding markers of a text editor.
	/// </summary>
	private static FoldingMargin GetFoldingMargin(TextEditor editor)
	{
		return editor
			.TextArea
			.LeftMargins
			.OfType<FoldingMargin>()
			.Single();
	}

	/// <summary>
	/// Returns the scroll viewer of the text editor of the upper half.
	/// </summary>
	private static ScrollViewer GetScrollViewer(DocumentEditorView editor)
	{
		return editor
			.GetControl<SplitDocumentEditor>(EditorName)
			.PrimaryEditor
			.GetVisualDescendants()
			.OfType<ScrollViewer>()
			.First(static x => x.Name == ScrollViewerName);
	}

	/// <summary>
	/// Returns the scroll viewer of the text editor of the lower half.
	/// </summary>
	private static ScrollViewer GetSplitScrollViewer(DocumentEditorView editor)
	{
		return editor
			.GetControl<SplitDocumentEditor>(EditorName)
			.FindSecondaryEditor()!
			.GetVisualDescendants()
			.OfType<ScrollViewer>()
			.First(static x => x.Name == ScrollViewerName);
	}

	/// <summary>
	/// Returns the behavior that keeps the view state of a view.
	/// </summary>
	private static DocumentViewStateBehavior GetViewStateBehavior(DocumentEditorView view)
	{
		return Interaction
			.GetBehaviors(view.GetControl<SplitDocumentEditor>(EditorName))
			.OfType<DocumentViewStateBehavior>()
			.Single();
	}
	#endregion
}
