using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using System;
using System.Reactive.Subjects;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels;

/// <summary>
/// Base of the view models of the lists of files, such as the copy history and the selected favorites.
/// </summary>
internal abstract partial class FileListViewModelBase : ObservableDisposableBase
{
	#region Properties
	/// <summary>
	/// Objects to highlight where the view shows them.
	/// </summary>
	public IObservable<ExplorerItemDtoBase> HighlightSignal => _highlightSignal;
	#endregion

	#region Auto-Generated Commands
	/// <inheritdoc cref="IContentCopier.CopyAsync" />
	[RelayCommand(CanExecute = nameof(CanCopyContent))]
	private void CopyContent(FileDto? file)
	{
		if (file is null)
		{
			return;
		}

		SelectFile(file);

		_exceptionHandler.Watch(CopyContentAsync(file));
	}

	/// <summary>
	/// Displays object in "Editor".
	/// </summary>
	[RelayCommand]
	private void ShowInEditor(Guid id) => _messenger.Send(new ShowInEditorMessage(id));
	#endregion

	#region Data
	/// <inheritdoc cref="IContentCopier" />
	private readonly IContentCopier _contentCopier;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <summary>
	/// Objects to highlight where the view shows them.
	/// </summary>
	private readonly Subject<ExplorerItemDtoBase> _highlightSignal = new();

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FileListViewModelBase" /> class.
	/// </summary>
	protected FileListViewModelBase(
		IContentCopier contentCopier,
		IMessenger messenger,
		ITaskExceptionHandler exceptionHandler)
	{
		_contentCopier = contentCopier;

		_exceptionHandler = exceptionHandler;

		_messenger = messenger;

		_disposables.Add(_highlightSignal);
	}
	#endregion

	#region Methods
	/// <summary>
	/// Selects a file of the list.
	/// </summary>
	protected abstract void SelectFile(FileDto file);
	#endregion

	#region Helpers
	/// <summary>
	/// Validates <see cref="CopyContentCommand" />.
	/// </summary>
	private static bool CanCopyContent(FileDto? file) => file?.IsOpened() != true;

	/// <summary>
	/// Copies the contents of a file of the list and highlights it; a shown copy history moves it at its next showing.
	/// </summary>
	private async Task CopyContentAsync(FileDto file)
	{
		if (!await _contentCopier
			.CopyAsync(file, showAtOnce: false)
			.ConfigureAwait(true))
		{
			return;
		}

		// The list may have closed while its file was copied.
		if (IsDisposed)
		{
			return;
		}

		_highlightSignal.OnNext(file);
	}
	#endregion
}
