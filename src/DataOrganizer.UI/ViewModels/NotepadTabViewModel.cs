using CommunityToolkit.Mvvm.ComponentModel;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Notepad.Interfaces;
using System.Text;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// View model for <c>NotepadTabView</c>: a tab of the notepad with its text and the state of its editor.
/// </summary>
internal sealed partial class NotepadTabViewModel : ObservableObject, INotepadTab
{
	#region Properties
	/// <summary>
	/// Text of the tab with its encoding, UTF-8 for a new text, and the switches of its editor; a notepad text has no file
	/// extension to take a language from.
	/// </summary>
	public DocumentEditorViewModel Editor { get; }

	/// <inheritdoc />
	IEncodedDocument INotepadTab.Editor => Editor;

	/// <inheritdoc />
	[ObservableProperty]
	public partial string FileName { get; set; }

	/// <inheritdoc />
	[ObservableProperty]
	public partial bool IsReadOnly { get; set; }

	/// <inheritdoc />
	[ObservableProperty]
	public partial string Name { get; set; }
	#endregion

	#region Constructors
	/// <summary>
	/// Creates the editor of the tab over the given text.
	/// </summary>
	public NotepadTabViewModel(
		IDocumentText document,
		string fileName,
		string name)
	{
		Editor = CreateEditor(document);

		FileName = fileName;

		Name = name;
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the editor of a text that has no bytes yet, which is in UTF-8.
	/// </summary>
	private static DocumentEditorViewModel CreateEditor(IDocumentText document)
	{
		DocumentEditorViewModel editor = new(document);

		editor
			.Codec
			.Read([], Encoding.UTF8.WebName);

		return editor;
	}
	#endregion
}
