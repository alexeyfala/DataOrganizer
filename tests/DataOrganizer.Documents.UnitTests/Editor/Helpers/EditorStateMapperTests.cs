using AwesomeAssertions;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.Editor.Helpers;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using NSubstitute;

namespace DataOrganizer.Documents.UnitTests.Editor.Helpers;

/// <summary>
/// Tests of <see cref="EditorStateMapper" /> type.
/// </summary>
[TestFixture]
internal sealed class EditorStateMapperTests
{
	#region Methods
	/// <summary>
	/// <see cref="EditorStateMapper.Apply" />: the values of the editor take those of the state, its view state included.
	/// </summary>
	[Test]
	public void Apply_Gives_The_Values_Those_Of_The_State()
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		FileEditorState state = new()
		{
			Bookmarks = [3, 7],
			CaretPosition = new()
			{
				Column = 2,
				Line = 3,
				VisualColumn = -1
			},
			FoldedBlocks = [12],
			FontSize = 18.5,
			ScrollOffset = new(15, 480),
			SelectionLength = 4,
			SelectionStart = 20,
			ShowEndOfLine = true,
			ShowSpaces = true,
			ShowTabs = true,
			UnfoldedBlocks = [40],
			WordWrap = true
		};

		ISyntaxRegistry syntaxRegistry = Substitute.For<ISyntaxRegistry>();

		// Act
		EditorStateMapper.Apply(values, state, syntaxRegistry);

		// Assert
		DocumentViewState expected = new()
		{
			Bookmarks = [3, 7],
			CaretPosition = new()
			{
				Column = 2,
				Line = 3,
				VisualColumn = -1
			},
			FoldedBlocks = [12],
			ScrollOffset = new()
			{
				X = 15.0,
				Y = 480.0
			},
			SelectionLength = 4,
			SelectionStart = 20,
			UnfoldedBlocks = [40]
		};

		values.ViewState
			.Should()
			.Be(expected);

		values.FontSize
			.Should()
			.Be(18.5);

		values.ShowEndOfLine
			.Should()
			.BeTrue();

		values.ShowSpaces
			.Should()
			.BeTrue();

		values.ShowTabs
			.Should()
			.BeTrue();

		values.WordWrap
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Apply" />: the caret of the view state keeps every field of the stored one.
	/// </summary>
	[Test]
	public void Apply_Keeps_Every_Field_Of_The_Caret()
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		FileEditorState state = new()
		{
			CaretPosition = new()
			{
				Column = 5,
				IsAtEndOfLine = true,
				Line = 3,
				VisualColumn = 4
			}
		};

		ISyntaxRegistry syntaxRegistry = Substitute.For<ISyntaxRegistry>();

		// Act
		EditorStateMapper.Apply(values, state, syntaxRegistry);

		// Assert
		CaretPosition? caret = values
			.ViewState?
			.CaretPosition;

		caret
			.Should()
			.Be(new CaretPosition
			{
				Column = 5,
				IsAtEndOfLine = true,
				Line = 3,
				VisualColumn = 4
			});
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Apply" />: a stored font size outside its limits takes the nearest one.
	/// </summary>
	[TestCase(0.0, FileEditorState.MinFontSize)]
	[TestCase(-3.0, FileEditorState.MinFontSize)]
	[TestCase(100.0, FileEditorState.MaxFontSize)]
	[TestCase(double.PositiveInfinity, FileEditorState.MaxFontSize)]
	public void Apply_Keeps_The_Font_Size_Within_Its_Limits(double stored, double expected)
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		FileEditorState state = new()
		{
			FontSize = stored
		};

		ISyntaxRegistry syntaxRegistry = Substitute.For<ISyntaxRegistry>();

		// Act
		EditorStateMapper.Apply(values, state, syntaxRegistry);

		// Assert
		values.FontSize
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Apply" />: a stored language is restored, none gives the default one, and a language
	/// without a grammar leaves the text plain.
	/// </summary>
	[TestCase(null, "powershell")]
	[TestCase("bat", "bat")]
	[TestCase(FileEditorState.PlainTextLanguage, null)]
	[TestCase("unknown", null)]
	public void Apply_Restores_The_Chosen_Syntax_Language(string? stored, string? expected)
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		values
			.DefaultSyntaxLanguage
			.Returns("powershell");

		FileEditorState state = new()
		{
			SyntaxLanguage = stored
		};

		ISyntaxRegistry syntaxRegistry = Substitute.For<ISyntaxRegistry>();

		// Only "bat" has a grammar; the others get null, not the empty string a bare substitute answers.
		syntaxRegistry
			.FindScope(Arg.Any<string>())
			.Returns((string?)null);

		syntaxRegistry
			.FindScope("bat")
			.Returns("source.batchfile");

		// Act
		EditorStateMapper.Apply(values, state, syntaxRegistry);

		// Assert
		values.SyntaxLanguage
			.Should()
			.Be(expected);
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Create" />: the stored caret keeps every field of the one of the view state.
	/// </summary>
	[Test]
	public void Create_Keeps_Every_Field_Of_The_Caret()
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		values.ViewState = new DocumentViewState
		{
			CaretPosition = new()
			{
				Column = 5,
				IsAtEndOfLine = true,
				Line = 3,
				VisualColumn = 4
			},
			ScrollOffset = default,
			SelectionLength = 0,
			SelectionStart = 0
		};

		// Act
		FileEditorState state = EditorStateMapper.Create(values, encoding: null, isEncrypted: false);

		// Assert
		state.CaretPosition
			.Should()
			.Be(new CaretPosition
			{
				Column = 5,
				IsAtEndOfLine = true,
				Line = 3,
				VisualColumn = 4
			});
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Create" />: the state keeps the values of the editor, its view state and the encoding,
	/// with the scroll offset in whole pixels.
	/// </summary>
	[Test]
	public void Create_Keeps_The_Values_Of_The_Editor()
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		values
			.DefaultSyntaxLanguage
			.Returns("powershell");

		values.FontSize = 18.5;

		values.ShowEndOfLine = true;

		values.ShowSpaces = true;

		values.ShowTabs = true;

		values.SyntaxLanguage = "bat";

		values.ViewState = new DocumentViewState
		{
			Bookmarks = [3, 7],
			CaretPosition = new()
			{
				Column = 2,
				Line = 3,
				VisualColumn = -1
			},
			FoldedBlocks = [12],
			ScrollOffset = new()
			{
				X = 15.6,
				Y = 480.2
			},
			SelectionLength = 4,
			SelectionStart = 20,
			UnfoldedBlocks = [40]
		};

		values.WordWrap = true;

		// Act
		FileEditorState state = EditorStateMapper.Create(values, "cp866", isEncrypted: false);

		// Assert
		FileEditorState expected = new()
		{
			Bookmarks = [3, 7],
			CaretPosition = new()
			{
				Column = 2,
				Line = 3,
				VisualColumn = -1
			},
			Encoding = "cp866",
			FoldedBlocks = [12],
			FontSize = 18.5,
			ScrollOffset = new(15, 480),
			SelectionLength = 4,
			SelectionStart = 20,
			ShowEndOfLine = true,
			ShowSpaces = true,
			ShowTabs = true,
			SyntaxLanguage = "bat",
			UnfoldedBlocks = [40],
			WordWrap = true
		};

		// A struct is compared by its members, or its arrays would be compared by reference.
		state
			.Should()
			.BeEquivalentTo(
				expected,
				options => options.ComparingByMembers<FileEditorState>().WithStrictOrdering());
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Create" />: an encrypted text keeps no folded or unfolded blocks, which would give away
	/// its outline, while its bookmarks stay.
	/// </summary>
	[Test]
	public void Create_Leaves_The_Blocks_Of_An_Encrypted_Text_Out()
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		values.ViewState = new DocumentViewState
		{
			Bookmarks = [3, 7],
			CaretPosition = new()
			{
				Column = 2,
				Line = 3,
				VisualColumn = -1
			},
			FoldedBlocks = [12],
			ScrollOffset = new()
			{
				X = 15.0,
				Y = 480.0
			},
			SelectionLength = 4,
			SelectionStart = 20,
			UnfoldedBlocks = [40]
		};

		// Act
		FileEditorState state = EditorStateMapper.Create(values, encoding: null, isEncrypted: true);

		// Assert
		state.FoldedBlocks
			.Should()
			.BeNull();

		state.UnfoldedBlocks
			.Should()
			.BeNull();

		state.Bookmarks
			.Should()
			.Equal(3, 7);
	}

	/// <summary>
	/// <see cref="EditorStateMapper.Create" />: the default language is stored as no choice, another one by its id, and
	/// plain text under an id of its own.
	/// </summary>
	[TestCase("powershell", "powershell", null)]
	[TestCase("powershell", "bat", "bat")]
	[TestCase("powershell", null, FileEditorState.PlainTextLanguage)]
	[TestCase(null, null, null)]
	[TestCase(null, "bat", "bat")]
	public void Create_Stores_The_Chosen_Syntax_Language(
		string? defaultLanguage,
		string? language,
		string? expected)
	{
		// Arrange
		IEditorStateValues values = Substitute.For<IEditorStateValues>();

		values
			.DefaultSyntaxLanguage
			.Returns(defaultLanguage);

		values.SyntaxLanguage = language;

		// Act
		FileEditorState state = EditorStateMapper.Create(values, encoding: null, isEncrypted: false);

		// Assert
		state.SyntaxLanguage
			.Should()
			.Be(expected);
	}
	#endregion
}
