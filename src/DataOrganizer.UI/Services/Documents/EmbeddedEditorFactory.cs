using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.UI.Interfaces.Documents;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.ViewModels;

namespace DataOrganizer.UI.Services.Documents;

/// <inheritdoc cref="IEmbeddedEditorFactory" />
internal sealed class EmbeddedEditorFactory : IEmbeddedEditorFactory
{
	#region Data
	/// <inheritdoc cref="IViewModelFactory" />
	private readonly IViewModelFactory _viewModelFactory;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="EmbeddedEditorFactory" /> class.
	/// </summary>
	public EmbeddedEditorFactory(IViewModelFactory viewModelFactory) => _viewModelFactory = viewModelFactory;
	#endregion

	#region Methods
	/// <inheritdoc />
	public EmbeddedEditorViewModelBase? Create(FileDto file)
	{
		EmbeddedEditorViewModelBase? viewModel = file.Kind switch
		{
			EntityKind.Dataset => _viewModelFactory.CreateViewModel<DatasetEditorViewModel>(),
			EntityKind.File => _viewModelFactory.CreateViewModel<EmbeddedFileEditorViewModel>(),
			_ => null
		};

		if (viewModel is null)
		{
			return null;
		}

		viewModel.Initialize(CreateSetup(file));

		return viewModel;
	}

	/// <summary>
	/// Returns what the editor of a file starts from, with the callbacks that report its changes back to the file.
	/// </summary>
	internal static EmbeddedEditorSetup CreateSetup(FileDto file)
	{
		return new()
		{
			FileId = file.Id,
			FileName = file.Name,
			InitialEditorState = file.EditorState,
			KeeperId = file.FindUnlockedKeeper()?.Id,
			Kind = file.Kind,
			SetEditorStateCallback = state => file.EditorState = state,
			SetUpdatedAtCallback = updatedAt => file.UpdatedAt = updatedAt
		};
	}
	#endregion
}
