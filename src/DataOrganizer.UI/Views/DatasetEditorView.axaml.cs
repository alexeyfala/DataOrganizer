using Avalonia.Controls;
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
}
