using Avalonia.Platform.Storage;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.UI.Interfaces.Views;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Services.Dialogs;

/// <inheritdoc cref="IFileSystemPicker" />
internal sealed class FileSystemPicker : IFileSystemPicker
{
	#region Data
	/// <inheritdoc cref="IWindowFinder" />
	private readonly IWindowFinder _windowFinder;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="FileSystemPicker" /> class.
	/// </summary>
	public FileSystemPicker(IWindowFinder windowFinder) => _windowFinder = windowFinder;
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<string?> SaveFileAsync(FileSaveParameters parameters)
	{
		if (FindStorageProvider() is not { } provider || await provider
			.SaveFilePickerAsync(FilePickerOptionsMapper.ToSaveOptions(parameters))
			.ConfigureAwait(false) is not { } file)
		{
			return null;
		}

		try
		{
			return file
				.Path
				.LocalPath;
		}
		finally
		{
			file.Dispose();
		}
	}

	/// <inheritdoc />
	public async Task<string[]> SelectFilesAsync(FileOpenParameters parameters)
	{
		if (FindStorageProvider() is not { } provider)
		{
			return [];
		}

		IReadOnlyList<IStorageFile> files = await provider
			.OpenFilePickerAsync(FilePickerOptionsMapper.ToOpenOptions(parameters))
			.ConfigureAwait(false);

		try
		{
			return [.. files.Select(x => x.Path.LocalPath)];
		}
		finally
		{
			files.ForEach(x => x.Dispose());
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Tries to get <see cref="IStorageProvider" /> of the main window.
	/// </summary>
	private IStorageProvider? FindStorageProvider()
	{
		return _windowFinder
			.FindMainWindow()?
			.StorageProvider;
	}
	#endregion
}
