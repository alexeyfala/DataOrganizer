using Avalonia.Controls;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.UI.ViewModels;

namespace DataOrganizer.UI.Views;

/// <summary>
/// Editor of the records of a dataset opened in the built-in editor.
/// </summary>
internal partial class DatasetEditorView : UserControl
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetEditorView" /> class.
	/// </summary>
	public DatasetEditorView() => InitializeComponent();

	/// <summary>
	/// Initializes a new instance of the <see cref="DatasetEditorView" /> class.
	/// </summary>
	public DatasetEditorView(DatasetEditorViewModel viewModel) : this() => DataContext = viewModel;
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="RecyclingElementFactory.SelectTemplateKey" /> handler that gives each record type a recycle pool of its
	/// own, so <see cref="ItemsRepeater" /> never reuses an element of one template for a record of another type: its
	/// bindings would silently fail against the mismatched visual tree.
	/// </summary>
	private void OnSelectRecordTemplateKey(object? sender, SelectTemplateEventArgs e)
	{
		e.TemplateKey = e.DataContext switch
		{
			KeyValueRecord => nameof(KeyValueRecord),
			ValueRecord => nameof(ValueRecord),
			RecordsGroup => nameof(RecordsGroup),
			_ => string.Empty
		};
	}
	#endregion
}
