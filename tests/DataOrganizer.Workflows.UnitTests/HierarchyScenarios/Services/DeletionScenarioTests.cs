using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Storage.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.Workflows.HierarchyScenarios.Messages;
using DataOrganizer.Workflows.HierarchyScenarios.Services;
using NSubstitute;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.UnitTests.HierarchyScenarios.Services;

/// <summary>
/// Tests of <see cref="DeletionScenario" /> type.
/// </summary>
[TestFixture]
internal sealed class DeletionScenarioTests
{
	#region Methods
	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted file is closed.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Closes_The_Deleted_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [file];

		IOpenFilesCloser openFilesCloser = Substitute.For<IOpenFilesCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(file, hierarchy)
				.Returns(true);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(openFilesCloser);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(file, hierarchy);

		// Assert
		openFilesCloser
			.Received(1)
			.Close(Arg.Is<IReadOnlyCollection<FileDto>>(x => x.Count == 1 && x.Contains(file)));
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: every file of the subtree of a deleted folder is closed.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Closes_The_Files_Of_A_Deleted_Folder()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		FolderDto subfolder = ItemDtoFactory.CreateFolderDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		subfolder
			.Children
			.Add(second);

		folder
			.Children
			.AddRange([first, subfolder]);

		Collection<ExplorerItemDtoBase> hierarchy = [folder];

		IOpenFilesCloser openFilesCloser = Substitute.For<IOpenFilesCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(folder, hierarchy)
				.Returns(true);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(openFilesCloser);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(folder, hierarchy);

		// Assert
		openFilesCloser
			.Received(1)
			.Close(Arg.Is<IReadOnlyCollection<FileDto>>(x => x.Count == 1 && x.Contains(first)));

		openFilesCloser
			.Received(1)
			.Close(Arg.Is<IReadOnlyCollection<FileDto>>(x => x.Count == 1 && x.Contains(second)));
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: the keys of a deleted folder are forgotten.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Discards_The_Keys_Of_A_Deleted_Folder()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateKeeperDto(isUnlocked: true);

		Collection<ExplorerItemDtoBase> hierarchy = [folder];

		IContentKeys contentKeys = Substitute.For<IContentKeys>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(folder, hierarchy)
				.Returns(true);

			builder.RegisterInstance(contentKeys);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(folder, hierarchy);

		// Assert
		contentKeys
			.Received(1)
			.DiscardKeys(folder);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted object asks to drop the key of its keeper, which nothing
	/// needs once nothing under the keeper is shown.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Discards_The_Unused_Key_Of_The_Deleted_Object([Values] bool isFolder)
	{
		// Arrange
		ExplorerItemDtoBase item = isFolder ? ItemDtoFactory.CreateFolderDto() : ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [item];

		IContentKeys contentKeys = Substitute.For<IContentKeys>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(item, hierarchy)
				.Returns(true);

			builder.RegisterInstance(contentKeys);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(item, hierarchy);

		// Assert
		contentKeys
			.Received(1)
			.DiscardUnusedKey(item);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted file leaves the keys of a folder subtree alone.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Keeps_The_Folder_Keys_For_A_Deleted_File()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [file];

		IContentKeys contentKeys = Substitute.For<IContentKeys>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(file, hierarchy)
				.Returns(true);

			builder.RegisterInstance(contentKeys);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(file, hierarchy);

		// Assert
		contentKeys
			.DidNotReceive()
			.DiscardKeys(Arg.Any<FolderDto>());
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: an object the database keeps leaves its files and keys alone.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Leaves_The_Files_And_Keys_When_The_Object_Is_Not_Deleted()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder
			.Children
			.Add(file);

		Collection<ExplorerItemDtoBase> hierarchy = [folder];

		IContentKeys contentKeys = Substitute.For<IContentKeys>();

		ICopyHistoryCleaner copyHistoryCleaner = Substitute.For<ICopyHistoryCleaner>();

		IOpenFilesCloser openFilesCloser = Substitute.For<IOpenFilesCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The database keeps the object
			hierarchyEditor
				.DeleteAsync(folder, hierarchy)
				.Returns(false);

			builder.RegisterInstance(contentKeys);

			builder.RegisterInstance(copyHistoryCleaner);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(openFilesCloser);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		bool result = await sut.DeleteAsync(folder, hierarchy);

		// Assert
		result
			.Should()
			.BeFalse();

		openFilesCloser
			.DidNotReceive()
			.Close(Arg.Any<IReadOnlyCollection<FileDto>>());

		copyHistoryCleaner
			.DidNotReceive()
			.Remove(Arg.Any<FileDto>());

		contentKeys
			.DidNotReceive()
			.DiscardKeys(Arg.Any<FolderDto>());

		contentKeys
			.DidNotReceive()
			.DiscardUnusedKey(Arg.Any<ExplorerItemDtoBase>());
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted object that held shown contents brings the auto-lock in
	/// line with what is left shown, and one that held none leaves the countdown as it runs.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Refreshes_The_Auto_Lock_Only_For_Shown_Contents([Values] bool isShown)
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(
			encryptionStatus: isShown ? EncryptionStatus.Decrypted : EncryptionStatus.Encrypted);

		FolderDto folder = ItemDtoFactory.CreateFolderDto(
			encryptionStatus: EncryptionStatus.Encrypted,
			children: [file]);

		Collection<ExplorerItemDtoBase> hierarchy = [folder];

		IAutoLockControl autoLockControl = Substitute.For<IAutoLockControl>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(folder, hierarchy)
				.Returns(true);

			builder.RegisterInstance(autoLockControl);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(folder, hierarchy);

		// Assert
		autoLockControl
			.Received(isShown ? 1 : 0)
			.RefreshAutoLock();
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted file leaves the copy history.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Removes_The_Deleted_File_From_The_Copy_History()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [file];

		ICopyHistoryCleaner copyHistoryCleaner = Substitute.For<ICopyHistoryCleaner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(file, hierarchy)
				.Returns(true);

			builder.RegisterInstance(copyHistoryCleaner);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(file, hierarchy);

		// Assert
		copyHistoryCleaner
			.Received(1)
			.Remove(file);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: every file of the subtree of a deleted folder leaves the copy
	/// history.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Removes_The_Files_Of_A_Deleted_Folder_From_The_Copy_History()
	{
		// Arrange
		FileDto first = ItemDtoFactory.CreateFileDto();

		FileDto second = ItemDtoFactory.CreateFileDto();

		FolderDto subfolder = ItemDtoFactory.CreateFolderDto();

		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		subfolder
			.Children
			.Add(second);

		folder
			.Children
			.AddRange([first, subfolder]);

		Collection<ExplorerItemDtoBase> hierarchy = [folder];

		ICopyHistoryCleaner copyHistoryCleaner = Substitute.For<ICopyHistoryCleaner>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(folder, hierarchy)
				.Returns(true);

			builder.RegisterInstance(copyHistoryCleaner);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(folder, hierarchy);

		// Assert
		copyHistoryCleaner
			.Received(1)
			.Remove(first);

		copyHistoryCleaner
			.Received(1)
			.Remove(second);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: an object the database deletes is reported deleted.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Returns_True_When_The_Object_Is_Deleted()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [file];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(file, hierarchy)
				.Returns(true);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		bool result = await sut.DeleteAsync(file, hierarchy);

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteAsync" />: a deleted file or folder is announced, one that stays is not.
	/// </summary>
	[Test]
	public async Task DeleteAsync_Tells_Of_The_Deleted_Object([Values] bool isFolder, [Values] bool isDeleted)
	{
		// Arrange
		ExplorerItemDtoBase item = isFolder ? ItemDtoFactory.CreateFolderDto() : ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [item];

		List<ObjectDeletedMessage> messages = [];

		StrongReferenceMessenger messenger = new();

		messenger.Register<ObjectDeletedMessage>(this, (_, message) => messages.Add(message));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			hierarchyEditor
				.DeleteAsync(item, hierarchy)
				.Returns(isDeleted);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance<IMessenger>(messenger);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteAsync(item, hierarchy);

		// Assert
		messages.Select(static x => x.Item)
			.Should()
			.Equal(isDeleted ? [item] : []);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteManyAsync" />: only the objects the database deleted are closed and returned.
	/// </summary>
	[Test]
	public async Task DeleteManyAsync_Closes_And_Returns_Only_The_Deleted_Objects()
	{
		// Arrange
		FileDto deleted = ItemDtoFactory.CreateFileDto();

		FileDto kept = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [deleted, kept];

		ExplorerItemDtoBase[] items = [deleted, kept];

		IOpenFilesCloser openFilesCloser = Substitute.For<IOpenFilesCloser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The database fails on the second object.
			hierarchyEditor
				.DeleteManyAsync(items, hierarchy)
				.Returns([deleted]);

			builder.RegisterInstance(hierarchyEditor);

			builder.RegisterInstance(openFilesCloser);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		IReadOnlyList<ExplorerItemDtoBase> result = await sut.DeleteManyAsync(items, hierarchy);

		// Assert
		result
			.Should()
			.Equal(deleted);

		openFilesCloser
			.Received(1)
			.Close(Arg.Is<IReadOnlyCollection<FileDto>>(x => x.Count == 1 && x.Contains(deleted)));

		openFilesCloser
			.DidNotReceive()
			.Close(Arg.Is<IReadOnlyCollection<FileDto>>(x => x.Contains(kept)));
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteManyAsync" />: only the objects the database deleted ask to drop the keys of
	/// their keepers.
	/// </summary>
	[Test]
	public async Task DeleteManyAsync_Discards_The_Unused_Keys_Of_The_Deleted_Objects()
	{
		// Arrange
		FileDto deleted = ItemDtoFactory.CreateFileDto();

		FileDto kept = ItemDtoFactory.CreateFileDto();

		Collection<ExplorerItemDtoBase> hierarchy = [deleted, kept];

		ExplorerItemDtoBase[] items = [deleted, kept];

		IContentKeys contentKeys = Substitute.For<IContentKeys>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The database fails on the second object.
			hierarchyEditor
				.DeleteManyAsync(items, hierarchy)
				.Returns([deleted]);

			builder.RegisterInstance(contentKeys);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteManyAsync(items, hierarchy);

		// Assert
		contentKeys
			.Received(1)
			.DiscardUnusedKey(deleted);

		contentKeys
			.DidNotReceive()
			.DiscardUnusedKey(kept);
	}

	/// <summary>
	/// <see cref="DeletionScenario.DeleteManyAsync" />: deleted objects that held shown contents bring the auto-lock in
	/// line with what is left shown once, and a shown object the database kept does not count.
	/// </summary>
	[Test]
	public async Task DeleteManyAsync_Refreshes_The_Auto_Lock_Once_For_Shown_Contents([Values] bool isShown)
	{
		// Arrange
		EncryptionStatus status = isShown ? EncryptionStatus.Decrypted : EncryptionStatus.Encrypted;

		FileDto first = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		FileDto second = ItemDtoFactory.CreateFileDto(encryptionStatus: status);

		FileDto kept = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		Collection<ExplorerItemDtoBase> hierarchy = [first, second, kept];

		ExplorerItemDtoBase[] items = [first, second, kept];

		IAutoLockControl autoLockControl = Substitute.For<IAutoLockControl>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHierarchyEditor hierarchyEditor = Substitute.For<IHierarchyEditor>();

			// The database fails on the last object.
			hierarchyEditor
				.DeleteManyAsync(items, hierarchy)
				.Returns([first, second]);

			builder.RegisterInstance(autoLockControl);

			builder.RegisterInstance(hierarchyEditor);
		});

		DeletionScenario sut = mock.Create<DeletionScenario>();

		// Act
		await sut.DeleteManyAsync(items, hierarchy);

		// Assert
		autoLockControl
			.Received(isShown ? 1 : 0)
			.RefreshAutoLock();
	}
	#endregion
}
