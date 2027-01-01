using DataOrganizer.Database.Entities.Extensions;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Enums;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.TextProcessing.Interfaces;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Workflows.SampleSeeding.Dto;
using DataOrganizer.Workflows.SampleSeeding.Helpers;
using DataOrganizer.Workflows.SampleSeeding.Interfaces;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.SampleSeeding.Services;

/// <inheritdoc cref="ISampleSeeder" />
[ExcludeFromCodeCoverage(Justification = "Sample data for debugging, kept without tests")]
internal sealed class SampleSeeder : ISampleSeeder
{
	#region Data
	/// <inheritdoc cref="IDbAccess" />
	private readonly IDbAccess _dbAccess;

	/// <inheritdoc cref="IEntityLoader" />
	private readonly IEntityLoader _entityLoader;

	/// <inheritdoc cref="IFolderProtection" />
	private readonly IFolderProtection _folderProtection;

	/// <inheritdoc cref="ISyntaxRegistry" />
	private readonly ISyntaxRegistry _syntaxRegistry;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SampleSeeder" /> class.
	/// </summary>
	public SampleSeeder(
		IDbAccess dbAccess,
		IEntityLoader entityLoader,
		IFolderProtection folderProtection,
		ISyntaxRegistry syntaxRegistry,
		TimeProvider timeProvider)
	{
		_dbAccess = dbAccess;

		_entityLoader = entityLoader;

		_folderProtection = folderProtection;

		_syntaxRegistry = syntaxRegistry;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task<FolderDto> SeedAsync(CancellationToken token = default) => SeedRunAsync(CreateSamplesAsync, token);

	/// <inheritdoc />
	public Task<FolderDto> SeedBrokenAsync(CancellationToken token = default)
	{
		return SeedRunAsync(static (tree, _) => Task.FromResult(BrokenSampleHierarchy.Create(tree)), token);
	}

	/// <inheritdoc />
	public Task<FolderDto> SeedLargeAsync(CancellationToken token = default)
	{
		return SeedRunAsync(static (tree, _) => Task.FromResult(LargeSampleHierarchy.Create(tree)), token);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the password of the encrypted folders in pinned storage the caller owns.
	/// </summary>
	private static PinnedSecret CreatePassword()
	{
		PinnedSecret password = new(SampleHierarchy.KeeperPassword.Length);

		SampleHierarchy
			.KeeperPassword
			.CopyTo(password.AsSpan());

		return password;
	}

	/// <summary>
	/// Returns the keys of the hotkey of a file, in the order they are pressed.
	/// </summary>
	private static KeyStroke[] ToHotkey(FileEntity file) => [.. file
		.Hotkeys
		.OrderBy(x => x.Index)
		.Select(x => new KeyStroke
		{
			Code = x.Code,
			Mask = x.Mask
		})];

	/// <summary>
	/// Creates the objects of an ordinary run, whose hotkeys keep clear of those saved.
	/// </summary>
	private async Task<SampleObjects> CreateSamplesAsync(SampleTree tree, CancellationToken token)
	{
		KeyStroke[][] takenHotkeys = await ReadHotkeysAsync(token).ConfigureAwait(false);

		return SampleHierarchy.Create(tree, takenHotkeys, _syntaxRegistry);
	}

	/// <summary>
	/// Changes the last byte of the stored contents of a file, which belongs to the tag of its ciphertext.
	/// </summary>
	private async Task DamageContentsAsync(Guid id, CancellationToken token)
	{
		ValidatedContents stored = await _dbAccess
			.GetFileContentsAsync(id, token)
			.ConfigureAwait(false);

		byte[] contents = stored.Contents;

		contents[^1] ^= byte.MaxValue;

		// The damage is not an edit, so the file keeps its date.
		await _dbAccess
			.UpdateFileContentsAsync(id, contents, null, token)
			.ConfigureAwait(false);
	}

	/// <summary>
	/// Returns the hotkeys of the saved files.
	/// </summary>
	private async Task<KeyStroke[][]> ReadHotkeysAsync(CancellationToken token)
	{
		FileEntity[] saved = await _dbAccess
			.GetAllFilesAsync(OptionalFileProperties.None, token)
			.ConfigureAwait(false);

		return [.. saved
			.Where(x => x.Hotkeys.Count > 0)
			.Select(ToHotkey)];
	}

	/// <summary>
	/// Saves the objects that <paramref name="create" /> makes in a tree after the objects of the root, encrypts and damages
	/// those meant for it and returns the folder of the run.
	/// </summary>
	private async Task<FolderDto> SeedRunAsync(Func<SampleTree, CancellationToken, Task<SampleObjects>> create, CancellationToken token)
	{
		// The database answers synchronously and the work is costly, so it leaves the caller's thread.
		await Task
			.CompletedTask
			.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);

		int rootIndex = await _dbAccess
			.CountOfAsync(x => x.ParentId == null, token)
			.ConfigureAwait(false);

		SampleTree tree = new(
			_timeProvider.GetLocalNow().DateTime,
			_timeProvider.GetEntityTimestamp(),
			rootIndex);

		SampleObjects samples = await create(tree, token).ConfigureAwait(false);

		FolderDto run = await WriteAsync(samples.Items, token).ConfigureAwait(false);

		// The folders are encrypted the way the menu does it, over a tree made of the saved objects.
		foreach (FolderDto keeper in run
			.Children
			.GetFoldersBy(x => samples.KeeperIds.Contains(x.Id))
			.ToArray())
		{
			using PinnedSecret password = CreatePassword();

			await _folderProtection
				.EncryptFolderAsync(
					keeper,
					[.. keeper.Children.GetFiles()],
					password,
					token)
				.ConfigureAwait(false);
		}

		foreach (Guid id in samples.DamagedFileIds)
		{
			await DamageContentsAsync(id, token).ConfigureAwait(false);
		}

		return run;
	}

	/// <summary>
	/// Saves the objects of a run and returns the folder of the run as a tree made of the saved objects.
	/// </summary>
	private async Task<FolderDto> WriteAsync(ExplorerItemBase[] items, CancellationToken token)
	{
		FolderEntity[] folders = [.. items.OfType<FolderEntity>()];

		FileEntity[] files = [.. items.OfType<FileEntity>()];

		await _dbAccess
			.AddFoldersAsync(folders, token)
			.ConfigureAwait(false);

		await _dbAccess
			.AddFilesAsync(files, token)
			.ConfigureAwait(false);

		// The folder of the run is the only root of the samples.
		return _entityLoader
			.Map(folders, files)
			.Items
			.OfType<FolderDto>()
			.Single();
	}
	#endregion
}
