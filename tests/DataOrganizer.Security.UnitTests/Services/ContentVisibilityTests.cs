using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Fakes;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.Services;
using DataOrganizer.Security.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.TestSupport.Common;
using DynamicData.Binding;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NSubstitute.ReceivedExtensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Security.UnitTests.Services;

/// <summary>
/// Tests of <see cref="ContentVisibility" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentVisibilityTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentVisibility.DiscardAllKeys" />: drops every held key.
	/// </summary>
	[Test]
	public void DiscardAllKeys_Locks_Every_Keeper()
	{
		// Arrange
		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.DiscardAllKeys();

		// Assert
		sessionKeyStore
			.Received(1)
			.LockAll();
	}

	/// <summary>
	/// <see cref="ContentVisibility.DiscardKeys" />: drops the keys of the folder and of every folder beneath it,
	/// even while their contents are shown.
	/// </summary>
	[Test]
	public void DiscardKeys_Locks_The_Folder_And_Its_Nested_Keepers()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FolderDto nested = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		nested.EncryptedDek = RandomValues.CreateBytes(10);

		nested.Parent = keeper;

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		nested
			.Children
			.Add(file);

		keeper
			.Children
			.Add(nested);

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.DiscardKeys(keeper);

		// Assert
		sessionKeyStore
			.Received(1)
			.Lock(keeper.Id);

		sessionKeyStore
			.Received(1)
			.Lock(nested.Id);

		sessionKeyStore
			.DidNotReceive()
			.Lock(file.Id);
	}

	/// <summary>
	/// <see cref="ContentVisibility.DiscardUnusedKey" />: an object taken out of a keeper keeps the key of the keeper
	/// while anything else under it is shown.
	/// </summary>
	[Test]
	public void DiscardUnusedKey_Keeps_The_Key_While_Another_Object_Is_Shown()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateKeeperDto();

		FileDto removed = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		removed.Parent = keeper;

		keeper
			.Children
			.Add(ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted));

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.DiscardUnusedKey(removed);

		// Assert
		sessionKeyStore
			.DidNotReceive()
			.Lock(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.DiscardUnusedKey" />: an object outside any keeper drops no key.
	/// </summary>
	[Test]
	public void DiscardUnusedKey_Leaves_The_Keys_For_An_Object_Outside_A_Keeper()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto();

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.DiscardUnusedKey(file);

		// Assert
		sessionKeyStore
			.DidNotReceive()
			.Lock(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.DiscardUnusedKey" />: an object taken out of a keeper drops the key of the keeper
	/// once nothing under it is shown.
	/// </summary>
	[Test]
	public void DiscardUnusedKey_Locks_The_Keeper_Once_Nothing_Under_It_Is_Shown()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateKeeperDto();

		FileDto removed = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		removed.Parent = keeper;

		keeper
			.Children
			.Add(ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted));

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.DiscardUnusedKey(removed);

		// Assert
		sessionKeyStore
			.Received(1)
			.Lock(keeper.Id);
	}

	/// <summary>
	/// <see cref="ContentVisibility.HideAllContents" />: hides every shown object, leaves the rest as it is and drops
	/// every held key.
	/// </summary>
	[Test]
	public void HideAllContents_Hides_The_Shown_Objects_And_Locks_Every_Keeper()
	{
		// Arrange
		FileDto shown = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		FileDto plain = ItemDtoFactory.CreateFileDto();

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.HideAllContents([shown, plain]);

		// Assert
		shown.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);

		plain.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.None);

		sessionKeyStore
			.Received(1)
			.LockAll();
	}

	/// <summary>
	/// <see cref="ContentVisibility.HideFileContents" />: hiding a file keeps the key of its keeper while another file
	/// of the keeper is still shown.
	/// </summary>
	[Test]
	public void HideFileContents_Keeps_The_Key_While_Another_File_Is_Shown()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto hidden = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		FileDto shown = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		hidden.Parent = keeper;

		shown.Parent = keeper;

		keeper
			.Children
			.AddRange([hidden, shown]);

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.HideFileContents(hidden);

		// Assert
		hidden.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);

		sessionKeyStore
			.DidNotReceive()
			.Lock(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.HideFileContents" />: hiding the last shown file of a keeper drops the key of the
	/// keeper.
	/// </summary>
	[Test]
	public void HideFileContents_Locks_The_Keeper_Of_The_Last_Shown_File()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		file.Parent = keeper;

		keeper
			.Children
			.Add(file);

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.HideFileContents(file);

		// Assert
		sessionKeyStore
			.Received(1)
			.Lock(keeper.Id);
	}

	/// <summary>
	/// <see cref="ContentVisibility.HideFolderContents" />: hiding a nested folder keeps the key of the keeper
	/// while anything else under it is still shown.
	/// </summary>
	[Test]
	public void HideFolderContents_Keeps_The_Key_While_The_Keeper_Has_Shown_Content()
	{
		// Arrange
		FolderDto keeper = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		keeper.EncryptedDek = RandomValues.CreateBytes(10);

		FolderDto nested = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		nested.Parent = keeper;

		keeper
			.Children
			.Add(nested);

		nested
			.Children
			.AddRange(ItemDtoFactory.CreateFileDtos(3, encryptionStatus: EncryptionStatus.Decrypted));

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.HideFolderContents(nested);

		// Assert
		sessionKeyStore
			.DidNotReceive()
			.Lock(Arg.Any<Guid>());

		nested.GetAllChildren()
			.Should()
			.OnlyContain(x => x.EncryptionStatus == EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.HideFolderContents" />: locks the keeper and marks the folder and all children as encrypted.
	/// </summary>
	[Test]
	public void HideFolderContents_Locks_The_Keeper_And_Marks_The_Subtree_Encrypted()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Decrypted);

		folder
			.Children
			.AddRange(ItemDtoFactory.CreateFileDtos(5));

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(sessionKeyStore));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		sut.HideFolderContents(folder);

		// Assert
		sessionKeyStore
			.Received(1)
			.Lock(folder.Id);

		folder.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);

		folder.GetAllChildren()
			.Should()
			.OnlyContain(x => x.EncryptionStatus == EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: a password answered on another thread leaves the shown file
	/// to the context of the caller.
	/// </summary>
	[Test]
	public void ShowFileContentsAsync_Answered_On_Another_Thread_Shows_The_File_Through_The_Context_Of_The_Caller()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		TaskCompletionSource<PinnedBuffer?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(answer.Task);

			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(true);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		List<SynchronizationContext?> shownOn = [];

		using IDisposable changes = file
			.WhenValueChanged(static x => x.EncryptionStatus, notifyOnInitialValue: false)
			.Subscribe(_ => shownOn.Add(SynchronizationContext.Current));

		QueueingSynchronizationContext context = new();

		SynchronizationContext? previous = SynchronizationContext.Current;

		SynchronizationContext.SetSynchronizationContext(context);

		try
		{
			// Act
			_ = sut.ShowFileContentsAsync(file);

			Task
				.Run(() => answer.SetResult(SecretFactory.CreateRandomKey(32)))
				.Wait();

			context.RunPosted();
		}
		finally
		{
			SynchronizationContext.SetSynchronizationContext(previous);
		}

		// Assert
		shownOn
			.Should()
			.Equal(context);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: the password of the keeper is asked for under a header that
	/// names the file.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Heads_The_Prompt_With_The_File()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// A cancelled prompt stops the flow right after it.
			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns((PinnedBuffer?)null);

			builder.RegisterInstance(unlocker);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		await sut.ShowFileContentsAsync(file);

		// Assert
		await unlocker.Received(1).RequestDekAsync(
			folder,
			Arg.Is<string>(x => x.EndsWith(QuoteBuilder.Build(file.Name))),
			Arg.Any<string>(),
			Arg.Any<CancellationToken>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: a key store that refuses the key leaves the file encrypted
	/// and turns the call down.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Keeps_The_File_Encrypted_When_The_Key_Is_Refused()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(SecretFactory.CreateRandomKey(32));

			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(false);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		bool result = await sut.ShowFileContentsAsync(file);

		// Assert
		result
			.Should()
			.BeFalse();

		file.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: a cancelled password prompt leaves the file encrypted and
	/// turns the call down.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Turns_Down_A_Cancelled_Password()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns((PinnedBuffer?)null);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		bool result = await sut.ShowFileContentsAsync(file);

		// Assert
		result
			.Should()
			.BeFalse();

		sessionKeyStore
			.DidNotReceive()
			.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: a file outside every keeper is turned down without asking
	/// for a password.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Turns_Down_A_File_Outside_A_Keeper()
	{
		// Arrange
		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(unlocker));

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		bool result = await sut.ShowFileContentsAsync(file);

		// Assert
		result
			.Should()
			.BeFalse();

		await unlocker.DidNotReceive().RequestDekAsync(
			Arg.Any<IPasswordKeeper>(),
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<CancellationToken>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: a key the store cannot open leaves the file encrypted and
	/// turns the call down.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Turns_Down_A_Key_That_Cannot_Be_Opened()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(SecretFactory.CreateRandomKey(32));

			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Throws(new CryptographicException());

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		bool result = await sut.ShowFileContentsAsync(file);

		// Assert
		result
			.Should()
			.BeFalse();

		file.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFileContentsAsync" />: unlocks the keeper and marks the file as decrypted, returning true.
	/// </summary>
	[Test]
	public async Task ShowFileContentsAsync_Unlocks_The_Keeper_And_Marks_The_File_Decrypted()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto();

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		FileDto file = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder
			.Children
			.Add(file);

		file.Parent = folder;

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(true);

			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(SecretFactory.CreateRandomKey(10));

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		bool result = await sut.ShowFileContentsAsync(file);

		// Assert
		result
			.Should()
			.BeTrue();

		sessionKeyStore
			.Received(1)
			.Unlock(folder.Id, Arg.Any<PinnedBuffer>());

		file.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Decrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFolderContentsAsync" />: a password answered on another thread leaves the shown
	/// folder to the context of the caller.
	/// </summary>
	[Test]
	public void ShowFolderContentsAsync_Answered_On_Another_Thread_Shows_The_Folder_Through_The_Context_Of_The_Caller()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		TaskCompletionSource<PinnedBuffer?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(answer.Task);

			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(true);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		List<SynchronizationContext?> shownOn = [];

		using IDisposable changes = folder
			.WhenValueChanged(static x => x.EncryptionStatus, notifyOnInitialValue: false)
			.Subscribe(_ => shownOn.Add(SynchronizationContext.Current));

		QueueingSynchronizationContext context = new();

		SynchronizationContext? previous = SynchronizationContext.Current;

		SynchronizationContext.SetSynchronizationContext(context);

		try
		{
			// Act
			_ = sut.ShowFolderContentsAsync(folder);

			Task
				.Run(() => answer.SetResult(SecretFactory.CreateRandomKey(32)))
				.Wait();

			context.RunPosted();
		}
		finally
		{
			SynchronizationContext.SetSynchronizationContext(previous);
		}

		// Assert
		shownOn
			.Should()
			.Equal(context);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFolderContentsAsync" />: the password of the keeper is asked for under a header
	/// that names the folder.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Heads_The_Prompt_With_The_Folder()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// A cancelled prompt stops the flow right after it.
			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns((PinnedBuffer?)null);

			builder.RegisterInstance(unlocker);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		await sut.ShowFolderContentsAsync(folder);

		// Assert
		await unlocker.Received(1).RequestDekAsync(
			folder,
			Arg.Is<string>(x => x.EndsWith(QuoteBuilder.Build(folder.Name))),
			Arg.Any<string>(),
			Arg.Any<CancellationToken>(),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFolderContentsAsync" />: a key store that refuses the key leaves the folder encrypted.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Keeps_The_Folder_Encrypted_When_The_Key_Is_Refused()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(SecretFactory.CreateRandomKey(32));

			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(false);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		await sut.ShowFolderContentsAsync(folder);

		// Assert
		folder
			.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFolderContentsAsync" />: a cancelled password prompt leaves the keeper locked and the
	/// folder encrypted.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Keeps_The_Keeper_Locked_When_The_Password_Is_Cancelled()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			// A cancelled prompt gives no key.
			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns((PinnedBuffer?)null);

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		await sut.ShowFolderContentsAsync(folder);

		// Assert
		folder.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Encrypted);

		sessionKeyStore
			.DidNotReceiveWithAnyArgs()
			.Unlock(default, default!);
	}

	/// <summary>
	/// <see cref="ContentVisibility.ShowFolderContentsAsync" />: unlocks the keeper and marks the folder and all children as decrypted.
	/// </summary>
	[Test]
	public async Task ShowFolderContentsAsync_Unlocks_The_Keeper_And_Marks_The_Subtree_Decrypted()
	{
		// Arrange
		FolderDto folder = ItemDtoFactory.CreateFolderDto(encryptionStatus: EncryptionStatus.Encrypted);

		folder.EncryptedDek = RandomValues.CreateBytes(10);

		folder
			.Children
			.AddRange(ItemDtoFactory.CreateFileDtos(5, encryptionStatus: EncryptionStatus.Encrypted));

		ISessionKeyStore sessionKeyStore = Substitute.For<ISessionKeyStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			sessionKeyStore
				.Unlock(Arg.Any<Guid>(), Arg.Any<PinnedBuffer>())
				.Returns(true);

			IKeeperUnlocker unlocker = Substitute.For<IKeeperUnlocker>();

			unlocker
				.RequestDekAsync(
					Arg.Any<IPasswordKeeper>(),
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<CancellationToken>(),
					Arg.Any<string>())
				.Returns(SecretFactory.CreateRandomKey(32));

			builder.RegisterInstance(unlocker);

			builder.RegisterInstance(sessionKeyStore);
		});

		ContentVisibility sut = mock.Create<ContentVisibility>();

		// Act
		await sut.ShowFolderContentsAsync(folder);

		// Assert
		folder.EncryptionStatus
			.Should()
			.Be(EncryptionStatus.Decrypted);

		folder.GetAllChildren().Select(x => x.EncryptionStatus)
			.Should()
			.OnlyContain(x => x == EncryptionStatus.Decrypted);

		sessionKeyStore
			.Received(1)
			.Unlock(folder.Id, Arg.Any<PinnedBuffer>());
	}
	#endregion
}
