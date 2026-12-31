using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Enums;
using DataOrganizer.Database.Repository.Exceptions;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Documents.DatasetRecords.Dto;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Documents.Editor.Messages;
using DataOrganizer.Documents.Editor.Services;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Services;
using DataOrganizer.Documents.UnitTests.Editor.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using DataOrganizer.UI.ViewModels;
using DataOrganizer.Workflows.SampleSeeding.Helpers;
using DynamicData.Binding;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace DataOrganizer.UI.UnitTests.ViewModels;

/// <summary>
/// Tests of <see cref="DatasetEditorViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class DatasetEditorViewModelTests
{
	#region Data
	/// <summary>
	/// Number of the records that the tests of the stored place load.
	/// </summary>
	private const int RecordCount = 50;

	/// <summary>
	/// Index of the record at the top in the tests of the stored place.
	/// </summary>
	private const int TopRecordIndex = 30;

	/// <summary>
	/// Distance from the top edge of the record at the top to the top of the list.
	/// </summary>
	private const double WithinRecordOffset = 7.0;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCommand" />: the group is added on the UI thread when the dialog answers
	/// there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task AddGroupCommand_Adds_The_Group_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Records.CollectionChanged += (_, _) => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task adding = sut
			.AddGroupCommand
			.ExecuteAsync(null);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10)
		});

		await adding;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCommand" />: the name of a group added to an encrypted dataset is declared
	/// sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task AddGroupCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.AddGroupCommand
			.ExecuteAsync(null);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCommand" />: a group added the way that scrolls to it does not fail the
	/// command when the dataset has closed before the dialog answers.
	/// </summary>
	[Test]
	public async Task AddGroupCommand_Does_Not_Fail_When_The_Dialog_Answers_After_Dispose()
	{
		// Arrange
		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		Task adding = sut
			.AddGroupCommand
			.ExecuteAsync(null);

		sut.Dispose();

		// Act
		answer.SetResult(new KeyValueInput
		{
			IsSecondaryConfirmed = true,
			Key = RandomString.Create(10)
		});

		// Assert
		Func<Task> act = () => adding;

		await act
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCommand" />: the dialog is headed by where the group goes, the dataset or
	/// a group of the same name, each in words of its own.
	/// </summary>
	[Test]
	public async Task AddGroupCommand_Heads_The_Dialog_With_The_Dataset_Or_The_Group()
	{
		// Arrange
		const string name = "Name";

		List<string> headers = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(x =>
				{
					headers.Add(x.Arg<KeyValueInputParameters>().Header);

					return Task.FromResult<KeyValueInput?>(null);
				});

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(fileName: name));

		RecordsGroup group = new()
		{
			Name = name
		};

		// Act
		await sut
			.AddGroupCommand
			.ExecuteAsync(null);

		await sut
			.AddGroupCommand
			.ExecuteAsync(group);

		// Assert
		headers
			.Should()
			.HaveCount(2)
			.And
			.AllSatisfy(static x => x.Should().EndWith(QuoteBuilder.Build(name)))
			.And
			.OnlyHaveUniqueItems();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCommand" />: the dialog offers a second way to confirm; the new group takes
	/// the selection from the record selected before, with no highlight, and one added the second way is scrolled to.
	/// </summary>
	[Test]
	public async Task AddGroupCommand_Selects_The_Group_Scrolling_To_It_Only_The_Second_Way([Values] bool isSecondary)
	{
		// Arrange
		List<Signal> signals = [];

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					IsSecondaryConfirmed = isSecondary,
					Key = RandomString.Create(10)
				});

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.SelectedRecord = new ValueRecord();

		using IDisposable scrolls = sut.ScrollToRecordSignal.Subscribe(x => signals.Add(new(true, x)));

		using IDisposable highlights = sut.HighlightSignal.Subscribe(x => signals.Add(new(false, x)));

		// Act
		await sut
			.AddGroupCommand
			.ExecuteAsync(null);

		// Assert
		Signal[] expected = isSecondary ? [new(true, sut.Records[0])] : [];

		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(static x => x.SecondaryConfirmText != null));

		signals
			.Should()
			.Equal(expected);

		sut.SelectedRecord
			.Should()
			.BeSameAs(sut.Records[0]);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCoreAsync" />: adds a group to the parent group (expanding it) or to the root records and persists the change.
	/// </summary>
	[Test]
	public async Task AddGroupCoreAsync_Adds_Group([Values] bool addToGroup)
	{
		// Arrange
		string name = RandomString.Create(10);

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = null;

		if (addToGroup)
		{
			group = new()
			{
				IsExpanded = false
			};
		}

		// Act
		await sut.AddGroupCoreAsync(name, group);

		// Assert
		if (addToGroup && group is not null)
		{
			group.Children
				.Should()
				.Contain(x => x is RecordsGroup);

			group
				.IsExpanded
				.Should()
				.BeTrue();
		}
		else
		{
			sut.Records
				.Should()
				.Contain(x => x is RecordsGroup);
		}

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCoreAsync" />: an edit of the records reports the date of change it is written
	/// with.
	/// </summary>
	[Test]
	public async Task AddGroupCoreAsync_Reports_The_Date_Of_Change()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder.RegisterInstance<TimeProvider>(time);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// Act
		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		// Assert
		reported
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCoreAsync" />: the records of a protected dataset are saved encrypted under its
	/// keeper.
	/// </summary>
	[Test]
	public async Task AddGroupCoreAsync_Saves_The_Records_Encrypted_Under_The_Keeper()
	{
		// Arrange
		byte[] contents = RandomValues.CreateBytes(10);

		Guid keeperId = Guid.NewGuid();

		IContentCipher contentCipher = Substitute.For<IContentCipher>();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(contents);

			contentCipher
				.TryEncrypt(Arg.Any<Guid>(), Arg.Any<ContentIdentity>(), Arg.Any<byte[]>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(contentCipher);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: keeperId));

		// Act
		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		// Assert
		contentCipher
			.Received(1)
			.TryEncrypt(keeperId, ContentIdentity.Contents, contents);

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddGroupCoreAsync" />: records the keeper refuses to encrypt are not written.
	/// </summary>
	[Test]
	public async Task AddGroupCoreAsync_Writes_Nothing_When_The_Encryption_Is_Refused()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			IContentCipher contentCipher = Substitute.For<IContentCipher>();

			// The cipher swallows the failure and answers with a refusal.
			contentCipher
				.TryEncrypt(Arg.Any<Guid>(), Arg.Any<ContentIdentity>(), Arg.Any<byte[]>())
				.Returns((byte[]?)null);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(contentCipher);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: Guid.NewGuid()));

		// Act
		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		// Assert
		await dbAccess
			.DidNotReceiveWithAnyArgs()
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCommand" />: the record is added on the UI thread when the dialog
	/// answers there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task AddKeyValueCommand_Adds_The_Record_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Records.CollectionChanged += (_, _) => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task adding = sut
			.AddKeyValueCommand
			.ExecuteAsync(null);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		});

		await adding;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCommand" />: the text entered into an encrypted dataset is declared sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task AddKeyValueCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.AddKeyValueCommand
			.ExecuteAsync(null);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCommand" />: the dialog is headed by where the record goes, the dataset or
	/// a group of the same name, each in words of its own.
	/// </summary>
	[Test]
	public async Task AddKeyValueCommand_Heads_The_Dialog_With_The_Dataset_Or_The_Group()
	{
		// Arrange
		const string name = "Name";

		List<string> headers = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(x =>
				{
					headers.Add(x.Arg<KeyValueInputParameters>().Header);

					return Task.FromResult<KeyValueInput?>(null);
				});

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(fileName: name));

		RecordsGroup group = new()
		{
			Name = name
		};

		// Act
		await sut
			.AddKeyValueCommand
			.ExecuteAsync(null);

		await sut
			.AddKeyValueCommand
			.ExecuteAsync(group);

		// Assert
		headers
			.Should()
			.HaveCount(2)
			.And
			.AllSatisfy(static x => x.Should().EndWith(QuoteBuilder.Build(name)))
			.And
			.OnlyHaveUniqueItems();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCommand" />: the value input field is masked only when the dataset is encrypted.
	/// </summary>
	[Test]
	public async Task AddKeyValueCommand_Masks_Value_Input_When_Encrypted([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.AddKeyValueCommand
			.ExecuteAsync(null);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x!.MaskValueInput == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCommand" />: the dialog offers a second way to confirm; the new record
	/// takes the selection from the record selected before, with no highlight, and one added the second way is scrolled to.
	/// </summary>
	[Test]
	public async Task AddKeyValueCommand_Selects_The_Record_Scrolling_To_It_Only_The_Second_Way([Values] bool isSecondary)
	{
		// Arrange
		List<Signal> signals = [];

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					IsSecondaryConfirmed = isSecondary,
					Key = RandomString.Create(10),
					Value = RandomString.Create(10)
				});

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.SelectedRecord = new ValueRecord();

		using IDisposable scrolls = sut.ScrollToRecordSignal.Subscribe(x => signals.Add(new(true, x)));

		using IDisposable highlights = sut.HighlightSignal.Subscribe(x => signals.Add(new(false, x)));

		// Act
		await sut
			.AddKeyValueCommand
			.ExecuteAsync(null);

		// Assert
		Signal[] expected = isSecondary ? [new(true, sut.Records[0])] : [];

		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(static x => x.SecondaryConfirmText != null));

		signals
			.Should()
			.Equal(expected);

		sut.SelectedRecord
			.Should()
			.BeSameAs(sut.Records[0]);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCoreAsync" />: adds a key-value record to the parent group (expanding it) or to the root records and persists the change.
	/// </summary>
	[Test]
	public async Task AddKeyValueCoreAsync_Adds_Key_And_Value_Record([Values] bool addToGroup)
	{
		// Arrange
		string key = RandomString.Create(10);

		string value = key;

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = null;

		if (addToGroup)
		{
			group = new()
			{
				IsExpanded = false
			};
		}

		// Act
		await sut.AddKeyValueCoreAsync(key, value, group);

		// Assert
		if (addToGroup && group is not null)
		{
			group.Children
				.Should()
				.Contain(x => x is KeyValueRecord);

			group
				.IsExpanded
				.Should()
				.BeTrue();
		}
		else
		{
			sut.Records
				.Should()
				.Contain(x => x is KeyValueRecord);
		}

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddKeyValueCoreAsync" />: a new record is hidden by default only when the dataset is encrypted.
	/// </summary>
	[Test]
	public async Task AddKeyValueCoreAsync_Hides_New_Record_When_Encrypted([Values] bool isEncrypted)
	{
		// Arrange
		string text = RandomString.Create(10);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut.AddKeyValueCoreAsync(text, text, group: null);

		// Assert
		sut.Records
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<KeyValueRecord>()
			.Which
			.IsHidden
			.Should()
			.Be(isEncrypted);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCommand" />: the record is added on the UI thread when the dialog answers
	/// there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task AddValueCommand_Adds_The_Record_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Records.CollectionChanged += (_, _) => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task adding = sut
			.AddValueCommand
			.ExecuteAsync(null);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10)
		});

		await adding;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCommand" />: the value added to an encrypted dataset is declared sensitive to
	/// the dialog.
	/// </summary>
	[Test]
	public async Task AddValueCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.AddValueCommand
			.ExecuteAsync(null);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCommand" />: the dialog is headed by where the record goes, the dataset or
	/// a group of the same name, each in words of its own.
	/// </summary>
	[Test]
	public async Task AddValueCommand_Heads_The_Dialog_With_The_Dataset_Or_The_Group()
	{
		// Arrange
		const string name = "Name";

		List<string> headers = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(x =>
				{
					headers.Add(x.Arg<KeyValueInputParameters>().Header);

					return Task.FromResult<KeyValueInput?>(null);
				});

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(fileName: name));

		RecordsGroup group = new()
		{
			Name = name
		};

		// Act
		await sut
			.AddValueCommand
			.ExecuteAsync(null);

		await sut
			.AddValueCommand
			.ExecuteAsync(group);

		// Assert
		headers
			.Should()
			.HaveCount(2)
			.And
			.AllSatisfy(static x => x.Should().EndWith(QuoteBuilder.Build(name)))
			.And
			.OnlyHaveUniqueItems();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCommand" />: the value input dialog masks the input only when the dataset is encrypted.
	/// </summary>
	[Test]
	public async Task AddValueCommand_Masks_Input_When_Encrypted([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.AddValueCommand
			.ExecuteAsync(null);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x!.MaskKeyInput == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCommand" />: the dialog offers a second way to confirm; the new record takes
	/// the selection from the record selected before, with no highlight, and one added the second way is scrolled to.
	/// </summary>
	[Test]
	public async Task AddValueCommand_Selects_The_Record_Scrolling_To_It_Only_The_Second_Way([Values] bool isSecondary)
	{
		// Arrange
		List<Signal> signals = [];

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(new KeyValueInput
				{
					IsSecondaryConfirmed = isSecondary,
					Key = RandomString.Create(10)
				});

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.SelectedRecord = new ValueRecord();

		using IDisposable scrolls = sut.ScrollToRecordSignal.Subscribe(x => signals.Add(new(true, x)));

		using IDisposable highlights = sut.HighlightSignal.Subscribe(x => signals.Add(new(false, x)));

		// Act
		await sut
			.AddValueCommand
			.ExecuteAsync(null);

		// Assert
		Signal[] expected = isSecondary ? [new(true, sut.Records[0])] : [];

		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(static x => x.SecondaryConfirmText != null));

		signals
			.Should()
			.Equal(expected);

		sut.SelectedRecord
			.Should()
			.BeSameAs(sut.Records[0]);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCoreAsync" />: adds a value record to the parent group (expanding it) or to the root records and persists the change.
	/// </summary>
	[Test]
	public async Task AddValueCoreAsync_Adds_Value_Record([Values] bool addToGroup)
	{
		// Arrange
		string value = RandomString.Create(10);

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = null;

		if (addToGroup)
		{
			group = new()
			{
				IsExpanded = false
			};
		}

		// Act
		await sut.AddValueCoreAsync(value, group);

		// Assert
		if (addToGroup && group is not null)
		{
			group.Children
				.Should()
				.Contain(x => x is ValueRecord);

			group
				.IsExpanded
				.Should()
				.BeTrue();
		}
		else
		{
			sut.Records
				.Should()
				.Contain(x => x is ValueRecord);
		}

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.AddValueCoreAsync" />: a new record is hidden by default only when the dataset is encrypted.
	/// </summary>
	[Test]
	public async Task AddValueCoreAsync_Hides_New_Record_When_Encrypted([Values] bool isEncrypted)
	{
		// Arrange
		string text = RandomString.Create(10);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut.AddValueCoreAsync(text, group: null);

		// Assert
		sut.Records
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ValueRecord>()
			.Which
			.IsHidden
			.Should()
			.Be(isEncrypted);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: deserializes the file contents and populates the records, marking the view model initialized.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Adds_Records()
	{
		// Arrange
		DatasetRecordBase[] records = [.. new SampleRecords().CreateRandomRecords()];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = RandomValues.CreateBytes(10),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			IJsonSerializer jsonSerializer = Substitute.For<IJsonSerializer>();

			jsonSerializer
				.Deserialize<DatasetRecordBase[]>(Arg.Any<byte[]>())
				.Returns(records);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(jsonSerializer);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsInitialized
			.Should()
			.BeTrue();

		sut.Records
			.Should()
			.Contain(records);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the records of a protected dataset come from its contents
	/// opened with the session key of its keeper.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Adds_The_Decrypted_Records()
	{
		// Arrange
		DatasetRecordBase[] records = [.. new SampleRecords().CreateRandomRecords()];

		Guid keeperId = Guid.NewGuid();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			byte[] stored = RandomValues.CreateBytes(16);

			byte[] opened = RandomValues.CreateBytes(10);

			ValidatedContents contents = new()
			{
				Contents = stored,
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			IContentCipher contentCipher = Substitute.For<IContentCipher>();

			contentCipher
				.TryDecrypt(keeperId, ContentIdentity.Contents, stored)
				.Returns(opened);

			IJsonSerializer jsonSerializer = Substitute.For<IJsonSerializer>();

			jsonSerializer
				.Deserialize<DatasetRecordBase[]>(opened)
				.Returns(records);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(contentCipher);

			builder.RegisterInstance(jsonSerializer);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: keeperId));

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.Records
			.Should()
			.Contain(records);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: contents that fail their check close the editor for
	/// changes, and the loading still ends.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Closes_The_Editor_When_The_Contents_Are_Damaged()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = RandomValues.CreateBytes(10),
				IsValid = false
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsContentUnavailable
			.Should()
			.BeTrue();

		sut.IsInitialized
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: contents the session key does not open close the editor for
	/// changes before any record is read, and the loading still ends.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Closes_The_Editor_When_The_Decryption_Fails()
	{
		// Arrange
		IJsonSerializer jsonSerializer = Substitute.For<IJsonSerializer>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = RandomValues.CreateBytes(10),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			IContentCipher contentCipher = Substitute.For<IContentCipher>();

			// The key does not open the contents.
			contentCipher
				.TryDecrypt(Arg.Any<Guid>(), ContentIdentity.Contents, Arg.Any<byte[]>())
				.Returns((byte[]?)null);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder.RegisterInstance(contentCipher);

			builder.RegisterInstance(jsonSerializer);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: Guid.NewGuid()));

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsContentUnavailable
			.Should()
			.BeTrue();

		sut.IsInitialized
			.Should()
			.BeTrue();

		jsonSerializer
			.DidNotReceive()
			.Deserialize<DatasetRecordBase[]>(Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: a read the database could not answer closes
	/// the editor for changes, and the loading still ends.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Closes_The_Editor_When_The_Read_Fails()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsContentUnavailable
			.Should()
			.BeTrue();

		sut.IsInitialized
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: contents read but not holding records close the editor for
	/// changes, and the loading still ends.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Closes_The_Editor_When_The_Records_Cannot_Be_Read()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = "not records"u8.ToArray(),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsContentUnavailable
			.Should()
			.BeTrue();

		sut.IsInitialized
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: contents that could not be read close every command that
	/// changes the records.
	/// </summary>
	[TestCaseSource(nameof(EditCommands))]
	public async Task ContainerLoadedAsync_Disables_The_Edit_Commands_When_The_Read_Fails(Func<DatasetEditorViewModel, ICommand> command)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		command(sut).CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: a dataset without records has no place to come back to, so its
	/// stored state is left unread.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Does_Not_Read_The_Stored_State_Without_Records()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		await dbAccess
			.DidNotReceive()
			.GetFileEditorStateAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the state read with the records is neither reported to the file
	/// nor saved again.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Does_Not_Save_The_Stored_State_Back()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			DatasetEditorState state = new()
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: once the contents are loaded, every command that changes the
	/// records can run.
	/// </summary>
	[TestCaseSource(nameof(EditCommands))]
	public async Task ContainerLoadedAsync_Enables_The_Edit_Commands(Func<DatasetEditorViewModel, ICommand> command)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		command(sut).CanExecute(null)
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: a stored state that cannot be read leaves no place to come back
	/// to, and the editor stays open.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Leaves_The_View_State_Unset_For_A_Damaged_Stored_State()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The stored state breaks off after its first character.
			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns("{");

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.ViewState
			.Should()
			.BeNull();

		sut.IsContentUnavailable
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the records are read once, however often the view loads.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Reads_The_Records_Once()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		await dbAccess
			.Received(1)
			.GetFileContentsAsync(Arg.Any<Guid>());

		sut.Records
			.Should()
			.HaveCount(RecordCount);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the place stored for the dataset comes with its records.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Reads_The_Stored_State()
	{
		// Arrange
		DatasetEditorState state = new()
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			dbAccess
				.GetFileEditorStateAsync(Arg.Any<Guid>())
				.Returns(serializer.Serialize(state));

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.ViewState
			.Should()
			.Be(state);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: a stored state that cannot be read is replaced by a new one, as
	/// in the file editor, and in the read-only mode it stays as it is.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Replaces_An_Unreadable_State([Values] bool isReadOnly)
	{
		// Arrange
		IEditorStateStore editorStateStore = Substitute.For<IEditorStateStore>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The stored state breaks off after its first character.
			editorStateStore
				.ReadAsync(Arg.Any<Guid>())
				.Returns("{");

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(editorStateStore);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		await editorStateStore
			.Received(1)
			.ReadAsync(Arg.Any<Guid>());

		await editorStateStore
			.ReceivedWithAnyArgs(isReadOnly ? 0 : 1)
			.WriteAsync(default, default!);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the stored state, which reaches the view through a binding, is
	/// set on the UI thread even when the store answers on another thread.
	/// </summary>
	[AvaloniaTest]
	public async Task ContainerLoadedAsync_Sets_The_View_State_On_The_UI_Thread()
	{
		// Arrange
		bool? isUiThread = null;

		TaskCompletionSource answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			SystemTextJsonSerializer serializer = new();

			ValidatedContents contents = new()
			{
				Contents = serializer.SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			string? state = serializer.Serialize(new DatasetEditorState
			{
				TopRecordIndex = TopRecordIndex,
				WithinRecordOffset = WithinRecordOffset
			});

			IEditorStateStore editorStateStore = Substitute.For<IEditorStateStore>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			// The store answers on a thread of the pool, as a read from the database may, once the test lets it.
			editorStateStore
				.ReadAsync(Arg.Any<Guid>())
				.Returns(_ => answer.Task.ContinueWith<string?>(_ => state, TaskScheduler.Default));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(editorStateStore);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		using IDisposable stateChanges = sut
			.WhenValueChanged(static x => x.ViewState, notifyOnInitialValue: false)
			.Subscribe(_ => isUiThread = Dispatcher.UIThread.CheckAccess());

		// Act
		Task loading = sut.ContainerLoadedAsync();

		answer.SetResult();

		await loading;

		// Assert
		isUiThread
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the record that waits for the dataset is shown before the
	/// loading ends, when the list would take its stored place.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Shows_The_Record_Before_The_Loading_Ends()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords("needle")));

			EditorTargetStore targets = new();

			// The view model stands for a file without an identifier.
			targets.Set(Guid.Empty, EditorTargetFactory.CreateRecordTarget(
				name: null,
				query: TextQueryFactory.CreateTextQuery()));

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		List<bool> loadedAtSignal = [];

		using IDisposable subscription = sut
			.ShowRecordSignal
			.Subscribe(_ => loadedAtSignal.Add(sut.IsInitialized));

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		loadedAtSignal
			.Should()
			.Equal(false);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: does not attempt deserialization when the file contents are empty, but still marks the view model initialized.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Skips_Empty_Contents_But_Marks_Initialized()
	{
		// Arrange
		IJsonSerializer jsonSerializer = Substitute.For<IJsonSerializer>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(jsonSerializer));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.IsInitialized
			.Should()
			.BeTrue();

		jsonSerializer
			.DidNotReceive()
			.Deserialize<DatasetRecordBase[]>(Arg.Any<byte[]>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the editor starts from the state it is given, which the file
	/// keeps from an earlier editor, and leaves the stored one unread.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Starts_From_The_Given_State()
	{
		// Arrange
		DatasetEditorState state = new()
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ValidatedContents contents = new()
			{
				Contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount)),
				IsValid = true
			};

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.Returns(contents);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(initialEditorState: new SystemTextJsonSerializer().Serialize(state)));

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.ViewState
			.Should()
			.Be(state);

		await dbAccess
			.DidNotReceive()
			.GetFileEditorStateAsync(Arg.Any<Guid>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ContainerLoadedAsync" />: the contents read for the records are wiped once they are
	/// loaded.
	/// </summary>
	[Test]
	public async Task ContainerLoadedAsync_Wipes_The_Contents_It_Read()
	{
		// Arrange
		byte[] contents = new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords(RecordCount));

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadUnlockedAsync(Arg.Any<Guid>(), Arg.Any<Guid?>())
				.Returns(new FileContentsReading
				{
					Contents = contents,
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.ContainerLoadedAsync();

		// Assert
		sut.Records
			.Should()
			.HaveCount(RecordCount);

		contents
			.Should()
			.OnlyContain(x => x == 0);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.CopyKeyValueToClipboardCommand" />: the key goes to the clipboard before the value, a
	/// hidden one too.
	/// </summary>
	[Test]
	public async Task CopyKeyValueToClipboardCommand_Copies_The_Key_And_The_Value([Values] bool isHidden)
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(clipboardWriter));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			IsHidden = isHidden,
			Key = "key",
			Value = "value"
		};

		// Act
		await sut
			.CopyKeyValueToClipboardCommand
			.ExecuteAsync(record);

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("key    value", isSensitive: false);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.CopyKeyValueToClipboardCommand" />: a copy that ends after the dataset is closed does
	/// not fail.
	/// </summary>
	[Test]
	public async Task CopyKeyValueToClipboardCommand_Does_Not_Fail_When_The_Copy_Ends_After_Dispose()
	{
		// Arrange
		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		TaskCompletionSource<bool> written = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(written.Task);

			builder.RegisterInstance(clipboardWriter);
		});

		DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		Task copy = sut
			.CopyKeyValueToClipboardCommand
			.ExecuteAsync(record);

		sut.Dispose();

		// Act
		written.SetResult(true);

		// Assert
		Func<Task> act = () => copy;

		await act
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.CopyKeyValueToClipboardCommand" />: encrypted copies are flagged sensitive, plaintext copies are not.
	/// </summary>
	[Test]
	public async Task CopyKeyValueToClipboardCommand_Flags_Sensitive_When_Encrypted([Values] bool isEncrypted)
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.CopyKeyValueToClipboardCommand
			.ExecuteAsync(record);

		// Assert
		if (isEncrypted)
		{
			await clipboard
				.Received(1)
				.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: true, isRestored: false);

			await clipboard
				.DidNotReceive()
				.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: false, isRestored: false);
		}
		else
		{
			await clipboard
				.Received(1)
				.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: false, isRestored: false);

			await clipboard
				.DidNotReceive()
				.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: true, isRestored: false);
		}
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.CopyKeyValueToClipboardCommand" />: the copied record is highlighted, and no other.
	/// </summary>
	[Test]
	public async Task CopyKeyValueToClipboardCommand_Highlights_The_Copied_Record()
	{
		// Arrange
		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		List<DatasetRecordBase> highlighted = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(true);

			builder.RegisterInstance(clipboardWriter);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		using IDisposable subscription = sut
			.HighlightSignal
			.Subscribe(highlighted.Add);

		// Act
		await sut
			.CopyKeyValueToClipboardCommand
			.ExecuteAsync(record);

		// Assert
		highlighted
			.Should()
			.Equal(record);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteGroupCommand" />: the question names the group by its name.
	/// </summary>
	[Test]
	public async Task DeleteGroupCommand_Asks_About_The_Group_By_Its_Name()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(confirmationPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup group = new()
		{
			Name = RandomString.Create(10)
		};

		// Act
		await sut
			.DeleteGroupCommand
			.ExecuteAsync(group);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Is<string>(x => x.Contains(QuoteBuilder.Build(group.Name), StringComparison.Ordinal)),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteKeyValueRecordCommand" />: the question names the record by its key, never by
	/// its hidden value.
	/// </summary>
	[Test]
	public async Task DeleteKeyValueRecordCommand_Asks_About_The_Record_By_Its_Key()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(confirmationPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			IsHidden = true,
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.DeleteKeyValueRecordCommand
			.ExecuteAsync(record);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Is<string>(x => x.Contains(QuoteBuilder.Build(record.Key), StringComparison.Ordinal)
				&& !x.Contains(record.Value!, StringComparison.Ordinal)),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteRecordAsync" />: the selection goes away with the deleted record, and with a
	/// deleted group that holds the selected record.
	/// </summary>
	[Test]
	public async Task DeleteRecordAsync_Clears_The_Selection_Inside_The_Deleted_Record([Values] bool isNested)
	{
		// Arrange
		ValueRecord selected = new();

		RecordsGroup group = new();

		if (isNested)
		{
			group.Children.Add(selected);
		}

		DatasetRecordBase[] records = isNested ? [group] : [group, selected];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange(records);

		sut.SelectedRecord = selected;

		// Act
		await sut.DeleteRecordAsync(isNested ? group : selected);

		// Assert
		sut.SelectedRecord
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteRecordAsync" />: removes the given record from the collection and persists the change.
	/// </summary>
	[Test]
	public async Task DeleteRecordAsync_Deletes_Record()
	{
		// Arrange
		DatasetRecordBase[] records = [.. new SampleRecords().CreateRandomRecords()];

		DatasetRecordBase toBeDeleted = records[0];

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange(records);

		// Act
		await sut.DeleteRecordAsync(toBeDeleted);

		// Assert
		sut.Records
			.Should()
			.NotContain(toBeDeleted);

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteRecordAsync" />: a save the database turned down neither
	/// escapes nor puts the record back.
	/// </summary>
	[Test]
	public async Task DeleteRecordAsync_Keeps_The_Record_Out_When_The_Save_Fails()
	{
		// Arrange
		DatasetRecordBase[] records = [.. new SampleRecords().CreateRandomRecords()];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateFileContentsAsync(
					Arg.Any<Guid>(),
					Arg.Any<byte[]>(),
					Arg.Any<DateTime?>())
				.ThrowsAsync(new DatabaseNotWritableException(DbConnectionStatus.FileUnreadable, nameof(IDbAccess)));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange(records);

		// Act
		Func<Task> act = () => sut.DeleteRecordAsync(records[0]);

		// Assert
		await act
			.Should()
			.NotThrowAsync();

		// The file still holds the record, so a refused save leaves the view ahead of what is stored.
		sut.Records
			.Should()
			.NotContain(records[0]);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteRecordAsync" />: the deletion of a record that neither is nor holds the
	/// selected one keeps the selection.
	/// </summary>
	[Test]
	public async Task DeleteRecordAsync_Keeps_The_Selection_Of_Another_Record()
	{
		// Arrange
		ValueRecord selected = new();

		RecordsGroup group = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange([group, selected]);

		sut.SelectedRecord = selected;

		// Act
		await sut.DeleteRecordAsync(group);

		// Assert
		sut.SelectedRecord
			.Should()
			.BeSameAs(selected);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteValueRecordCommand" />: the question about a hidden value shows its mask,
	/// never the value.
	/// </summary>
	[Test]
	public async Task DeleteValueRecordCommand_Asks_About_A_Hidden_Value_By_Its_Mask()
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(confirmationPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string value = RandomString.Create(10);

		string mask = SecretMask.Apply(value, isHidden: true)!;

		ValueRecord record = new()
		{
			IsHidden = true,
			Value = value
		};

		// Act
		await sut
			.DeleteValueRecordCommand
			.ExecuteAsync(record);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Is<string>(x => x.Contains(mask, StringComparison.Ordinal) && !x.Contains(value, StringComparison.Ordinal)),
			Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteValueRecordCommand" />: the question about a record of an encrypted dataset is
	/// declared sensitive.
	/// </summary>
	[Test]
	public async Task DeleteValueRecordCommand_Declares_The_Question_Of_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(confirmationPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.DeleteValueRecordCommand
			.ExecuteAsync(new ValueRecord());

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			isEncrypted);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.DeleteValueRecordCommand" />: the record is deleted on the UI thread when the
	/// question is answered there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task DeleteValueRecordCommand_Deletes_The_Record_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		ValueRecord record = new()
		{
			Value = RandomString.Create(10)
		};

		sut
			.Records
			.Add(record);

		sut.Records.CollectionChanged += (_, _) => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task deleting = sut
			.DeleteValueRecordCommand
			.ExecuteAsync(record);

		answer.SetResult(true);

		await deleting;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="ObservableDisposableBase.Dispose" />: the editor releases the signal that highlights a record, so no view
	/// can subscribe to it any more.
	/// </summary>
	[Test]
	public void Dispose_Releases_The_Highlight_Signal()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		sut.Dispose();

		// Assert
		Action subscribe = () => sut.HighlightSignal.Subscribe(static _ => { });

		subscribe
			.Should()
			.Throw<ObjectDisposedException>();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditKeyValueCommand" />: the text edited in an encrypted dataset is declared sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task EditKeyValueCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.EditKeyValueCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x!.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditKeyValueCommand" />: the record is changed on the UI thread when the dialog
	/// answers there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditKeyValueCommand_Edits_The_Record_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		using IDisposable changes = record
			.WhenValueChanged(static x => x.Value, notifyOnInitialValue: false)
			.Subscribe(_ => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

		// Act
		Task editing = sut
			.EditKeyValueCommand
			.ExecuteAsync(record);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		});

		await editing;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditKeyValueCommand" />: the dialog is headed by the key of the record, never by its
	/// hidden value.
	/// </summary>
	[Test]
	public async Task EditKeyValueCommand_Heads_The_Dialog_With_The_Key()
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			IsHidden = true,
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.EditKeyValueCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Header.EndsWith(QuoteBuilder.Build(record.Key), StringComparison.Ordinal)
				&& !x.Header.Contains(record.Value!, StringComparison.Ordinal)));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditKeyValueCommand" />: the value input field is masked only when the record is hidden.
	/// </summary>
	[Test]
	public async Task EditKeyValueCommand_Masks_Value_Input_When_Hidden([Values] bool isHidden)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			IsHidden = isHidden,
			Key = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.EditKeyValueCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x!.MaskValueInput == isHidden));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditKeyValueCoreAsync" />: updates the record's key and value, persisting only when the values actually changed.
	/// </summary>
	[Test]
	public async Task EditKeyValueCoreAsync_Edits_Record([Values] bool isSameValue)
	{
		// Arrange
		string key = RandomString.Create(10);

		string value = RandomString.Create(10);

		KeyValueRecord target = new();

		if (isSameValue)
		{
			target.Key = key;

			target.Value = value;
		}

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.EditKeyValueCoreAsync(target, key, value);

		// Assert
		target.Key
			.Should()
			.Be(key);

		target.Value
			.Should()
			.Be(value);

		await dbAccess.Received(isSameValue ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCommand" />: the note of an encrypted dataset is declared sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task EditNoteCommand_Declares_The_Note_Of_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		RecordsGroup record = new()
		{
			Name = RandomString.Create(10),
			Note = RandomString.Create(10)
		};

		// Act
		await sut
			.EditNoteCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			isEncrypted);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCommand" />: the note is changed on the UI thread when the dialog answers
	/// there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditNoteCommand_Edits_The_Note_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<TextInputResult> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		ValueRecord record = new();

		using IDisposable changes = record
			.WhenValueChanged(static x => x.Note, notifyOnInitialValue: false)
			.Subscribe(_ => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

		// Act
		Task editing = sut
			.EditNoteCommand
			.ExecuteAsync(record);

		answer.SetResult(new TextInputResult(true, RandomString.Create(10)));

		await editing;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCommand" />: the note dialog of a group is headed by its name.
	/// </summary>
	[Test]
	public async Task EditNoteCommand_Heads_The_Dialog_Of_A_Group_With_Its_Name()
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup record = new()
		{
			Name = RandomString.Create(10),
			Note = RandomString.Create(10)
		};

		// Act
		await sut
			.EditNoteCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			record.Note,
			record.Name,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCommand" />: the note dialog of a key-value record is headed by its key.
	/// </summary>
	[Test]
	public async Task EditNoteCommand_Heads_The_Dialog_Of_A_Key_Value_Record_With_Its_Key()
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		KeyValueRecord record = new()
		{
			Key = RandomString.Create(10),
			Note = RandomString.Create(10),
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.EditNoteCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			record.Note,
			record.Key,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCommand" />: the note dialog of a value record is headed by the text the
	/// record shows: its value, or the mask of a hidden one.
	/// </summary>
	[Test]
	public async Task EditNoteCommand_Heads_The_Dialog_Of_A_Value_Record_With_Its_Shown_Text([Values] bool isHidden)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			textInputPrompt
				.RequestMultilineTextAsync(
					Arg.Any<string>(),
					Arg.Any<string>(),
					Arg.Any<bool>())
				.Returns(new TextInputResult());

			builder.RegisterInstance(textInputPrompt);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string value = RandomString.Create(10);

		string header = isHidden
			? SecretMask.Apply(value, isHidden: true)!
			: value;

		ValueRecord record = new()
		{
			IsHidden = isHidden,
			Note = RandomString.Create(10),
			Value = value
		};

		// Act
		await sut
			.EditNoteCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestMultilineTextAsync(
			record.Note,
			header,
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCoreAsync" />: updates the record's note, persisting only when the note actually changed.
	/// </summary>
	[Test]
	public async Task EditNoteCoreAsync_Edits_Note_Of_Record([Values] bool isSameValue)
	{
		// Arrange
		string note = RandomString.Create(10);

		ValueRecord target = new();

		if (isSameValue)
		{
			target.Note = note;
		}

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.EditNoteCoreAsync(target, note);

		// Assert
		target.Note
			.Should()
			.Be(note);

		await dbAccess.Received(isSameValue ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditNoteCoreAsync" />: an empty note given to a record without one, or no note given
	/// to a record with an empty one, changes nothing and is not persisted.
	/// </summary>
	[Test]
	public async Task EditNoteCoreAsync_Takes_An_Empty_Note_For_No_Note([Values] bool isNoteGiven)
	{
		// Arrange
		string? oldNote = isNoteGiven ? null : string.Empty;

		ValueRecord target = new()
		{
			Note = oldNote
		};

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.EditNoteCoreAsync(target, isNoteGiven ? string.Empty : null);

		// Assert
		target.Note
			.Should()
			.Be(oldNote);

		await dbAccess.DidNotReceive().UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditValueCommand" />: the value edited in an encrypted dataset is declared sensitive to
	/// the dialog.
	/// </summary>
	[Test]
	public async Task EditValueCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.EditValueCommand
			.ExecuteAsync(new ValueRecord());

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditValueCommand" />: the record is changed on the UI thread when the dialog
	/// answers there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditValueCommand_Edits_The_Record_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		ValueRecord record = new()
		{
			Value = RandomString.Create(10)
		};

		using IDisposable changes = record
			.WhenValueChanged(static x => x.Value, notifyOnInitialValue: false)
			.Subscribe(_ => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

		// Act
		Task editing = sut
			.EditValueCommand
			.ExecuteAsync(record);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10)
		});

		await editing;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditValueCommand" />: the dialog about a hidden value is headed by its mask, never by
	/// the value.
	/// </summary>
	[Test]
	public async Task EditValueCommand_Heads_The_Dialog_Of_A_Hidden_Value_With_Its_Mask()
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string value = RandomString.Create(10);

		string mask = SecretMask.Apply(value, isHidden: true)!;

		ValueRecord record = new()
		{
			IsHidden = true,
			Value = value
		};

		// Act
		await sut
			.EditValueCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Header.EndsWith(QuoteBuilder.Build(mask), StringComparison.Ordinal)
				&& !x.Header.Contains(value, StringComparison.Ordinal)));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditValueCommand" />: the value input dialog masks the input only when the record is hidden.
	/// </summary>
	[Test]
	public async Task EditValueCommand_Masks_Input_When_Hidden([Values] bool isHidden)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		ValueRecord record = new()
		{
			IsHidden = isHidden,
			Value = RandomString.Create(10)
		};

		// Act
		await sut
			.EditValueCommand
			.ExecuteAsync(record);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x!.MaskKeyInput == isHidden));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.EditValueCoreAsync" />: updates the record's value, persisting only when the value actually changed.
	/// </summary>
	[Test]
	public async Task EditValueCoreAsync_Edits_Record([Values] bool isSameValue)
	{
		// Arrange
		string value = RandomString.Create(10);

		ValueRecord target = new();

		if (isSameValue)
		{
			target.Value = value;
		}

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.EditValueCoreAsync(target, value);

		// Assert
		target.Value
			.Should()
			.Be(value);

		await dbAccess.Received(isSameValue ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ExpandCollapseCoreAsync" />: an edit whose save failed goes with the next save, which
	/// then writes the date of change of the edit.
	/// </summary>
	[Test]
	public async Task ExpandCollapseCoreAsync_Dates_An_Edit_Whose_Save_Failed()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			// The save of the edit fails, the next one succeeds.
			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(
					Task.FromException<bool>(new InvalidOperationException()),
					Task.FromResult(true));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// The new group starts expanded.
		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		// Act
		await sut.ExpandCollapseCoreAsync(null, false);

		// Assert
		reported
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ExpandCollapseCoreAsync" />: expanded groups are saved as a change of view, which keeps
	/// the date of change of the dataset.
	/// </summary>
	[Test]
	public async Task ExpandCollapseCoreAsync_Keeps_The_Date_Of_Change()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			// A save as an edit would take its date from this clock.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.Add(new RecordsGroup
			{
				IsExpanded = false
			});

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// Act
		await sut.ExpandCollapseCoreAsync(null, true);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.ReceivedWithAnyArgs(1)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ExpandCollapseCoreAsync" />: sets the expanded state of all groups, in a group or at the root, and persists it.
	/// </summary>
	[Test]
	public async Task ExpandCollapseCoreAsync_Sets_The_Expanded_State([Values] bool expand, [Values] bool inGroup)
	{
		// Arrange
		RecordsGroup[] groups = [.. new SampleRecords()
			.CreateGroups(50)
			.ToArray()
			.ForEach(x => x.IsExpanded = !expand)];

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = inGroup ? new() : null;

		// Whichever collection holds the records, the rest of the test reads the same.
		ObservableCollection<DatasetRecordBase> target = group is not null
			? group.Children
			: sut.Records;

		target.AddRange(groups);

		// Act
		await sut.ExpandCollapseCoreAsync(group, expand);

		// Assert
		target
			.Should()
			.Contain(groups);

		groups
			.Should()
			.OnlyContain(x => x.IsExpanded == expand);

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.IsEncrypted" />: reflects whether a password keeper is known.
	/// </summary>
	[Test]
	public void IsEncrypted_Reflects_KeeperId()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Assert
		sut.IsEncrypted
			.Should()
			.BeFalse();

		// Act
		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: Guid.NewGuid()));

		// Assert
		sut.IsEncrypted
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.IsHiddenChangedAsync" />: a value shown or hidden is saved as a change of view, which
	/// keeps the date of change of the dataset.
	/// </summary>
	[Test]
	public async Task IsHiddenChangedAsync_Keeps_The_Date_Of_Change()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			// A save as an edit would take its date from this clock.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// Act
		await sut.IsHiddenChangedAsync();

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.ReceivedWithAnyArgs(1)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.IsHiddenChangedAsync" />: persists the content only when not read-only.
	/// </summary>
	[Test]
	public async Task IsHiddenChangedAsync_Persists_Only_When_Editable([Values] bool isReadOnly)
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.IsReadOnly = isReadOnly;

		// Act
		await sut.IsHiddenChangedAsync();

		// Assert
		await dbAccess.Received(isReadOnly ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.IsHiddenChangedAsync" />: the other parts of the application learn of a hidden value
	/// in the read-only mode too, where nothing is saved.
	/// </summary>
	[Test]
	public async Task IsHiddenChangedAsync_Tells_Of_Hidden_Values([Values] bool isReadOnly)
	{
		// Arrange
		List<DatasetValuesHiddenMessage> messages = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			messenger.Register<List<DatasetValuesHiddenMessage>, DatasetValuesHiddenMessage>(
				messages,
				static (recipient, message) => recipient.Add(message));

			builder.RegisterInstance<IMessenger>(messenger);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(Guid.NewGuid()));

		sut.IsReadOnly = isReadOnly;

		// Act
		await sut.IsHiddenChangedAsync();

		// Assert
		messages
			.Should()
			.Equal(new DatasetValuesHiddenMessage(sut.FileId, sut.Records));
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.IsInitialized" />: the commands that change the records wait until the
	/// contents are loaded.
	/// </summary>
	[TestCaseSource(nameof(EditCommands))]
	public void IsInitialized_Gates_The_Edit_Commands(Func<DatasetEditorViewModel, ICommand> command)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		bool canExecute = command(sut).CanExecute(null);

		// Assert
		sut.IsInitialized
			.Should()
			.BeFalse();

		canExecute
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.IsReadOnly" />: no command that changes the records runs in the read-only
	/// mode.
	/// </summary>
	[TestCaseSource(nameof(EditCommands))]
	public void IsReadOnly_Disables_The_Edit_Commands(Func<DatasetEditorViewModel, ICommand> command)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		sut.IsReadOnly = true;

		// Assert
		command(sut).CanExecute(null)
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.MoveRecordAsync" />: a record dropped before the contents are loaded stays where it is.
	/// </summary>
	[Test]
	public async Task MoveRecordAsync_Does_Nothing_Before_The_Contents_Are_Loaded()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		using AutoMock mock = AutoMock.GetLoose();

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange([first, second]);

		DatasetRecordMove move = new()
		{
			Index = 2,
			Record = first,
			Target = sut.Records
		};

		// Act
		await sut.MoveRecordAsync(move);

		// Assert
		sut.Records
			.Should()
			.Equal(first, second);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.MoveRecordAsync" />: a record dropped into records that could not be read stays where it
	/// is.
	/// </summary>
	[Test]
	public async Task MoveRecordAsync_Does_Nothing_When_The_Contents_Are_Unavailable()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		sut
			.Records
			.AddRange([first, second]);

		DatasetRecordMove move = new()
		{
			Index = 2,
			Record = first,
			Target = sut.Records
		};

		// Act
		await sut.MoveRecordAsync(move);

		// Assert
		sut.Records
			.Should()
			.Equal(first, second);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.MoveRecordAsync" />: a record dropped onto its own edge stays where it is, so nothing is
	/// saved.
	/// </summary>
	[Test]
	public async Task MoveRecordAsync_Leaves_A_Record_At_Its_Own_Edge()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		int changes = 0;

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(serializer);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		sut
			.Records
			.AddRange([first, second, third]);

		sut.Records.CollectionChanged += (_, _) => changes++;

		// The slot right after the first record is where the second one already is.
		DatasetRecordMove move = new()
		{
			Index = 1,
			Record = second,
			Target = sut.Records
		};

		// Act
		await sut.MoveRecordAsync(move);

		// Assert
		changes
			.Should()
			.Be(0);

		await dbAccess
			.DidNotReceiveWithAnyArgs()
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.MoveRecordAsync" />: moves the dropped record and saves the records, doing neither when
	/// the dataset is read-only.
	/// </summary>
	[Test]
	public async Task MoveRecordAsync_Moves_And_Saves_Only_When_Editable([Values] bool isReadOnly)
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		ValueRecord third = new();

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(serializer);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		sut.IsReadOnly = isReadOnly;

		sut
			.Records
			.AddRange([first, second, third]);

		DatasetRecordMove move = new()
		{
			Index = 3,
			Record = first,
			Target = sut.Records
		};

		DatasetRecordBase[] expected = isReadOnly
			? [first, second, third]
			: [second, third, first];

		// Act
		await sut
			.MoveRecordCommand
			.ExecuteAsync(move);

		// Assert
		sut.Records
			.Should()
			.Equal(expected);

		await dbAccess.Received(isReadOnly ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.MoveRecordAsync" />: moved records are an edit, which reports the date of change it is
	/// written with.
	/// </summary>
	[Test]
	public async Task MoveRecordAsync_Reports_The_Date_Of_Change()
	{
		// Arrange
		ValueRecord first = new();

		ValueRecord second = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(serializer);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder.RegisterInstance<TimeProvider>(time);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		sut
			.Records
			.AddRange([first, second]);

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		DatasetRecordMove move = new()
		{
			Index = 2,
			Record = first,
			Target = sut.Records
		};

		// Act
		await sut.MoveRecordAsync(move);

		// Assert
		reported
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.Receive(DatasetRecordsMessage)" />: the editor answers for its own dataset once its
	/// records are loaded, and not when they could not be read.
	/// </summary>
	[TestCase(true, true, true, true)]
	[TestCase(true, false, true, false)]
	[TestCase(true, true, false, false)]
	[TestCase(false, true, true, false)]
	public async Task Receive_DatasetRecords_Answers_For_The_Loaded_Dataset(
		bool isOwnDataset,
		bool isLoaded,
		bool isReadable,
		bool isAnswered)
	{
		// Arrange
		Guid fileId = Guid.NewGuid();

		StrongReferenceMessenger messenger = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(isReadable ? [] : null);

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance<IMessenger>(messenger);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(fileId));

		if (isLoaded)
		{
			await sut.ContainerLoadedAsync();
		}

		// Act
		IReadOnlyList<DatasetRecordBase>? records = messenger.RequestDatasetRecords(isOwnDataset ? fileId : Guid.NewGuid());

		// Assert
		records
			.Should()
			.BeSameAs(isAnswered ? sut.Records : null);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: records the database could not write go to
	/// the reporter of database failures at each attempt and stay unsaved.
	/// </summary>
	[Test]
	public async Task Receive_Flush_Hands_A_Failed_Write_To_The_Failure_Reporter()
	{
		// Arrange
		InvalidOperationException failure = new();

		IDbFailureReporter failureReporter = Substitute.For<IDbFailureReporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ThrowsAsyncForAnyArgs(failure);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			builder.RegisterInstance(failureReporter);

			builder.RegisterInstance(fileContentsWriter);

			builder.RegisterInstance(serializer);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		IReadOnlyCollection<bool> responses = await flush.GetResponsesAsync();

		// Assert
		responses
			.Should()
			.Equal(false);

		failureReporter
			.Received(2)
			.Report(failure, Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: in read-only mode a flush writes nothing,
	/// not even records whose save failed.
	/// </summary>
	[Test]
	public async Task Receive_Flush_In_Read_Only_Mode_Writes_Nothing()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(Task.FromException<bool>(new InvalidOperationException()));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		sut.IsReadOnly = true;

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		IReadOnlyCollection<bool> responses = await flush.GetResponsesAsync();

		// Assert
		responses
			.Should()
			.Equal(true);

		// Only the failed save of the new group
		await dbAccess
			.ReceivedWithAnyArgs(1)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: a flush writes again a change of view whose
	/// save failed, still without a date of change.
	/// </summary>
	[Test]
	public async Task Receive_Flush_Keeps_The_Date_Of_A_View_Change_Whose_Save_Failed()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			// The save of the change fails, the next one succeeds.
			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(
					Task.FromException<bool>(new InvalidOperationException()),
					Task.FromResult(true));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			// A save as an edit would take its date from this clock.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		await sut.IsHiddenChangedAsync();

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		await flush.GetResponsesAsync();

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.ReceivedWithAnyArgs(2)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: records the database did not take, as the key
	/// of the session refused them or the file is gone, stay unsaved, and each attempt shows an error.
	/// </summary>
	[Test]
	public async Task Receive_Flush_Tells_Of_Records_The_Database_Did_Not_Take([Values(FileContentsWriteStatus.Closed, FileContentsWriteStatus.Missing)] FileContentsWriteStatus status)
	{
		// Arrange
		INotificationService notification = Substitute.For<INotificationService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = status
				});

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			builder.RegisterInstance(fileContentsWriter);

			builder.RegisterInstance(notification);

			builder.RegisterInstance(serializer);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		IReadOnlyCollection<bool> responses = await flush.GetResponsesAsync();

		// Assert
		responses
			.Should()
			.Equal(false);

		notification
			.Received(2)
			.ShowErrorSnackbar(Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: a flush writes nothing while every change is
	/// saved, so the date of change stays as it is.
	/// </summary>
	[Test]
	public async Task Receive_Flush_Writes_Nothing_Without_A_Failed_Save()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		IReadOnlyCollection<bool> responses = await flush.GetResponsesAsync();

		// Assert
		responses
			.Should()
			.Equal(true);

		// Only the save of the new group
		await dbAccess
			.ReceivedWithAnyArgs(1)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(FlushEditorsMessage)" />: a flush writes the records again after their
	/// save failed.
	/// </summary>
	[Test]
	public async Task Receive_Flush_Writes_The_Records_Whose_Save_Failed()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(_ => RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(
					Task.FromException<bool>(new InvalidOperationException()),
					Task.FromResult(true));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.AddGroupCoreAsync(RandomString.Create(10), null);

		FlushEditorsMessage flush = new();

		// Act
		sut.Receive(flush);

		IReadOnlyCollection<bool> responses = await flush.GetResponsesAsync();

		// Assert
		responses
			.Should()
			.Equal(true);

		await dbAccess
			.ReceivedWithAnyArgs(2)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(OpenAtTargetMessage)" />: a note that is asked for opens at its match
	/// nearest to the place it was found at, and one that holds no match any more stays closed, though the record is shown.
	/// </summary>
	[TestCase("needle and needle", 11, 11)]
	[TestCase("needle and needle", 3, 0)]
	[TestCase("edited", 0, null)]
	[TestCase(null, 0, null)]
	[TestCase("needle", null, null)]
	public async Task Receive_OpenAtTarget_Finds_The_Match_In_The_Note(
		string? note,
		int? noteOffset,
		int? expectedStart)
	{
		// Arrange
		EditorTargetStore targets = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			// The value matches too, so the record is found without its note.
			DatasetRecordBase[] records =
			[
				new ValueRecord
				{
					Note = note,
					Value = "needle"
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(records));

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		List<ShownRecord> shown = [];

		using IDisposable subscription = sut
			.ShowRecordSignal
			.Subscribe(shown.Add);

		targets.Set(sut.FileId, EditorTargetFactory.CreateRecordTarget(
			name: null,
			query: TextQueryFactory.CreateTextQuery(),
			noteOffset: noteOffset));

		TextPlace? expected = expectedStart is { } start
			? new(start, "needle".Length)
			: null;

		// Act
		sut.Receive(new OpenAtTargetMessage(ItemDtoFactory.CreateFileDto()));

		// Assert
		shown
			.Should()
			.Equal(new ShownRecord(sut.Records[0], expected));
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(OpenAtTargetMessage)" />: a dataset without the match keeps the selection
	/// and shows no record, but still takes the focus.
	/// </summary>
	[Test]
	public async Task Receive_OpenAtTarget_Keeps_The_Selection_Without_The_Match()
	{
		// Arrange
		EditorTargetStore targets = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(DatasetRecordFactory.CreateValueRecords("edited")));

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		DatasetRecordBase selected = sut.Records[0];

		sut.SelectedRecord = selected;

		int focusCount = 0;

		List<ShownRecord> shown = [];

		using IDisposable focusSubscription = sut
			.FocusSignal
			.Subscribe(_ => focusCount++);

		using IDisposable recordSubscription = sut
			.ShowRecordSignal
			.Subscribe(shown.Add);

		targets.Set(sut.FileId, EditorTargetFactory.CreateRecordTarget(
			name: null,
			query: TextQueryFactory.CreateTextQuery()));

		// Act
		sut.Receive(new OpenAtTargetMessage(ItemDtoFactory.CreateFileDto()));

		// Assert
		shown
			.Should()
			.BeEmpty();

		sut.SelectedRecord
			.Should()
			.BeSameAs(selected);

		focusCount
			.Should()
			.Be(1);
	}

	/// <summary>
	/// <see cref="EmbeddedEditorViewModelBase.Receive(OpenAtTargetMessage)" />: the record found is selected and shown in its
	/// group, and the group opened for it is saved as a change of the view, while a group open already or the read-only mode
	/// leaves nothing to save.
	/// </summary>
	[TestCase(false, false, 1)]
	[TestCase(true, false, 0)]
	[TestCase(false, true, 0)]
	public async Task Receive_OpenAtTarget_Shows_The_Record_In_Its_Open_Group(
		bool isExpanded,
		bool isReadOnly,
		int saveCount)
	{
		// Arrange
		EditorTargetStore targets = new();

		IFileContentsWriter fileContentsWriter = Substitute.For<IFileContentsWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsOpener contentsOpener = Substitute.For<IFileContentsOpener>();

			DatasetRecordBase[] records =
			[
				new RecordsGroup
				{
					Children = [.. DatasetRecordFactory.CreateValueRecords("needle")],
					IsExpanded = isExpanded
				}
			];

			contentsOpener
				.OpenAsync(default, default, default, default)
				.ReturnsForAnyArgs(new SystemTextJsonSerializer().SerializeToUtf8Bytes(records));

			fileContentsWriter
				.WriteAsync(default, default, default!, default, default)
				.ReturnsForAnyArgs(new FileContentsWriting
				{
					Status = FileContentsWriteStatus.Written
				});

			builder.RegisterInstance<IEditorTargets>(targets);

			builder.RegisterInstance(contentsOpener);

			builder.RegisterInstance(fileContentsWriter);

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		sut.IsReadOnly = isReadOnly;

		RecordsGroup group = (RecordsGroup)sut.Records[0];

		List<ShownRecord> shown = [];

		using IDisposable subscription = sut
			.ShowRecordSignal
			.Subscribe(shown.Add);

		targets.Set(sut.FileId, EditorTargetFactory.CreateRecordTarget(
			name: null,
			query: TextQueryFactory.CreateTextQuery()));

		// Act
		sut.Receive(new OpenAtTargetMessage(ItemDtoFactory.CreateFileDto()));

		// Assert
		shown
			.Should()
			.Equal(new ShownRecord(group.Children[0], NotePlace: null));

		sut.SelectedRecord
			.Should()
			.BeSameAs(group.Children[0]);

		group.IsExpanded
			.Should()
			.BeTrue();

		await fileContentsWriter.Received(saveCount).WriteAsync(
			Arg.Any<Guid>(),
			Arg.Any<Guid?>(),
			Arg.Any<byte[]>(),
			FileContentsChange.View,
			Arg.Any<CancellationToken>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.RenameGroupCommand" />: the name of a group of an encrypted dataset is declared
	/// sensitive to the dialog.
	/// </summary>
	[Test]
	public async Task RenameGroupCommand_Declares_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.RenameGroupCommand
			.ExecuteAsync(new RecordsGroup());

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.IsSensitive == isEncrypted));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.RenameGroupCommand" />: the dialog is headed by the rename of the group.
	/// </summary>
	[Test]
	public async Task RenameGroupCommand_Heads_The_Dialog_With_The_Name_Of_The_Group()
	{
		// Arrange
		RecordsGroup group = new()
		{
			Name = "Group"
		};

		ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(textInputPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut
			.RenameGroupCommand
			.ExecuteAsync(group);

		// Assert
		await textInputPrompt.Received(1).RequestKeyValueInputAsync(
			Arg.Is<KeyValueInputParameters>(x => x.Header.EndsWith(QuoteBuilder.Build(group.Name))));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.RenameGroupCommand" />: the group is renamed on the UI thread when the dialog
	/// answers there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task RenameGroupCommand_Renames_The_Group_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<KeyValueInput?> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITextInputPrompt textInputPrompt = Substitute.For<ITextInputPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			textInputPrompt
				.RequestKeyValueInputAsync(Arg.Any<KeyValueInputParameters>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(textInputPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup group = new()
		{
			Name = RandomString.Create(10)
		};

		using IDisposable changes = group
			.WhenValueChanged(static x => x.Name, notifyOnInitialValue: false)
			.Subscribe(_ => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess()));

		// Act
		Task renaming = sut
			.RenameGroupCommand
			.ExecuteAsync(group);

		answer.SetResult(new KeyValueInput
		{
			Key = RandomString.Create(10)
		});

		await renaming;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.RenameGroupCoreAsync" />: updates the group's name, persisting only when the name actually changed.
	/// </summary>
	[Test]
	public async Task RenameGroupCoreAsync_Renames_Group([Values] bool isSameValue)
	{
		// Arrange
		string name = RandomString.Create(10);

		RecordsGroup group = new();

		if (isSameValue)
		{
			group.Name = name;
		}

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		// Act
		await sut.RenameGroupCoreAsync(group, name);

		// Assert
		group.Name
			.Should()
			.Be(name);

		await dbAccess.Received(isSameValue ? 0 : 1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ShowHideCoreAsync" />: hidden values are saved as a change of view, which keeps the date
	/// of change of the dataset.
	/// </summary>
	[Test]
	public async Task ShowHideCoreAsync_Keeps_The_Date_Of_Change()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			// A save as an edit would take its date from this clock.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.Add(new ValueRecord());

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// Act
		await sut.ShowHideCoreAsync(null, true);

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.ReceivedWithAnyArgs(1)
			.UpdateFileContentsAsync(default, default!, default, default);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ShowHideCoreAsync" />: sets the hidden state of all records, in a group or at the root, and persists it.
	/// </summary>
	[Test]
	public async Task ShowHideCoreAsync_Sets_The_Hidden_State([Values] bool hide, [Values] bool inGroup)
	{
		// Arrange
		const int count = 50;

		SampleRecords samples = new();

		ValueRecordBase[] records = [.. samples
			.CreateValueRecords(count)
			.Concat<ValueRecordBase>(samples.CreateKeyValueRecords(count))
			.ToArray()
			.ForEach(x => x.IsHidden = !hide)];

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = inGroup ? new() : null;

		// Whichever collection holds the records, the rest of the test reads the same.
		ObservableCollection<DatasetRecordBase> target = group is not null
			? group.Children
			: sut.Records;

		target.AddRange(records);

		// Act
		await sut.ShowHideCoreAsync(group, hide);

		// Assert
		target
			.Should()
			.Contain(records);

		records
			.Should()
			.OnlyContain(x => x.IsHidden == hide);

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ShowHideCoreAsync" />: the other parts of the application learn of values hidden all at
	/// once, not of values shown.
	/// </summary>
	[Test]
	public async Task ShowHideCoreAsync_Tells_Of_Hidden_Values([Values] bool hide)
	{
		// Arrange
		List<DatasetValuesHiddenMessage> messages = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			StrongReferenceMessenger messenger = new();

			messenger.Register<List<DatasetValuesHiddenMessage>, DatasetValuesHiddenMessage>(
				messages,
				static (recipient, message) => recipient.Add(message));

			builder.RegisterInstance<IMessenger>(messenger);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.Add(new ValueRecord { IsHidden = !hide });

		// Nothing is saved in this mode, so the test needs no database.
		sut.IsReadOnly = true;

		// Act
		await sut.ShowHideCoreAsync(null, hide);

		// Assert
		messages
			.Should()
			.HaveCount(hide ? 1 : 0);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAscendingCommand" />: sorts the records of a group only once the user agrees.
	/// </summary>
	[Test]
	public async Task SortAscendingCommand_Sorts_The_Group_Once_Confirmed([Values] bool isConfirmed)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(isConfirmed);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup group = CreateGroup("B", "A");

		sut
			.Records
			.Add(group);

		// Act
		await sut
			.SortAscendingCommand
			.ExecuteAsync(group);

		// Assert
		group.Children
			.OfType<ValueRecord>()
			.Select(static x => x.Value)
			.Should()
			.Equal(isConfirmed ? ["A", "B"] : ["B", "A"]);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAscendingDescendingCommand" />: the question about the order of an encrypted dataset
	/// is declared sensitive.
	/// </summary>
	[Test]
	public async Task SortAscendingDescendingCommand_Declares_The_Question_Of_An_Encrypted_Dataset_Sensitive([Values] bool isEncrypted)
	{
		// Arrange
		IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(confirmationPrompt));

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(keeperId: isEncrypted ? Guid.NewGuid() : null));

		// Act
		await sut
			.SortAscendingDescendingCommand
			.ExecuteAsync(ListSortDirection.Ascending);

		// Assert
		await confirmationPrompt.Received(1).RequestYesNoAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			isEncrypted);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAscendingDescendingCommand" />: sorts the whole list in the chosen direction.
	/// </summary>
	[TestCase(ListSortDirection.Ascending, new[] { "A", "B", "C" })]
	[TestCase(ListSortDirection.Descending, new[] { "C", "B", "A" })]
	public async Task SortAscendingDescendingCommand_Sorts_The_List_In_The_Direction(ListSortDirection direction, string[] expected)
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange([.. CreateGroup("B", "A", "C").Children]);

		// Act
		await sut
			.SortAscendingDescendingCommand
			.ExecuteAsync(direction);

		// Assert
		sut.Records
			.OfType<ValueRecord>()
			.Select(static x => x.Value)
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAscendingDescendingCommand" />: the list is sorted on the UI thread when the
	/// question is answered there after the command has started.
	/// </summary>
	[AvaloniaTest]
	public async Task SortAscendingDescendingCommand_Sorts_The_List_On_The_UI_Thread()
	{
		// Arrange
		List<bool> changedOnUiThread = [];

		TaskCompletionSource<bool> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			// The dialog answers on the UI thread once the test closes it.
			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(answer.Task);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut
			.Records
			.AddRange([.. CreateGroup("B", "A").Children]);

		sut.Records.CollectionChanged += (_, _) => changedOnUiThread.Add(Dispatcher.UIThread.CheckAccess());

		// Act
		Task sorting = sut
			.SortAscendingDescendingCommand
			.ExecuteAsync(ListSortDirection.Ascending);

		answer.SetResult(true);

		await sorting;

		// Assert
		changedOnUiThread
			.Should()
			.NotBeEmpty()
			.And
			.OnlyContain(static x => x);
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAsync" />: a read-only dataset is never written back. The check
	/// lives in the save path, so it holds for every change that persists the records.
	/// </summary>
	[Test]
	public async Task SortAsync_Does_Not_Persist_A_Read_Only_Dataset()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		sut.IsReadOnly = true;

		sut
			.Records
			.AddRange(new SampleRecords().CreateRandomRecords(eachTypes: 5));

		// Act
		await sut.SortAsync(group: null, ListSortDirection.Ascending);

		// Assert
		await dbAccess.DidNotReceive().UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAsync" />: sorted records are an edit, which reports the date of change it is
	/// written with.
	/// </summary>
	[Test]
	public async Task SortAsync_Reports_The_Date_Of_Change()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));

			time.SetLocalTimeZone(TestTimeZone.AheadOfUtc);

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.UpdateFileContentsAsync(default, default!, default, default)
				.ReturnsForAnyArgs(true);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder.RegisterInstance<TimeProvider>(time);
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		DateTime? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setUpdatedAtCallback: x => reported = x));

		// Act
		await sut.SortAsync(null, ListSortDirection.Ascending);

		// Assert
		reported
			.Should()
			.Be(new DateTime(2026, 12, 10, 12, 0, 0));
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortAsync" />: sorts the records of a group or of the root in the given direction and persists them.
	/// </summary>
	[Test]
	public async Task SortAsync_Sorts_The_Records([Values] ListSortDirection direction, [Values] bool inGroup)
	{
		// Arrange
		DatasetRecordBase[] records = [.. new SampleRecords().CreateRandomRecords(eachTypes: 5)];

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup? group = inGroup ? new() : null;

		// Whichever collection holds the records, the rest of the test reads the same.
		ObservableCollection<DatasetRecordBase> target = group is not null
			? group.Children
			: sut.Records;

		target.AddRange(records);

		// Act
		await sut.SortAsync(group, direction);

		// Assert
		target
			.Should()
			.HaveCount(records.Length);

		// The records follow the order of the current culture, as the assertions would compare by code point otherwise.
		if (direction == ListSortDirection.Ascending)
		{
			target.OfType<ValueRecord>()
				.Should()
				.BeInAscendingOrder(x => x.Value, StringComparer.CurrentCulture);
		}
		else
		{
			target.OfType<ValueRecord>()
				.Should()
				.BeInDescendingOrder(x => x.Value, StringComparer.CurrentCulture);
		}

		await dbAccess.Received(1).UpdateFileContentsAsync(
			Arg.Any<Guid>(),
			Arg.Any<byte[]>(),
			Arg.Any<DateTime?>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.SortDescendingCommand" />: sorts the records of a group descending once the user
	/// agrees.
	/// </summary>
	[Test]
	public async Task SortDescendingCommand_Sorts_The_Group_Descending()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IConfirmationPrompt confirmationPrompt = Substitute.For<IConfirmationPrompt>();

			IJsonSerializer serializer = Substitute.For<IJsonSerializer>();

			confirmationPrompt
				.RequestYesNoAsync(Arg.Any<string>(), Arg.Any<string>())
				.Returns(true);

			serializer
				.SerializeToUtf8Bytes(Arg.Any<ObservableCollection<DatasetRecordBase>>())
				.Returns(RandomValues.CreateBytes(10));

			builder.RegisterInstance(confirmationPrompt);

			builder.RegisterInstance(serializer);

			builder.RegisterInstance(Substitute.For<IDbAccess>());

			builder
				.RegisterType<FileContentsWriter>()
				.As<IFileContentsWriter>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		RecordsGroup group = CreateGroup("A", "B");

		sut
			.Records
			.Add(group);

		// Act
		await sut
			.SortDescendingCommand
			.ExecuteAsync(group);

		// Assert
		group.Children
			.OfType<ValueRecord>()
			.Select(static x => x.Value)
			.Should()
			.Equal("B", "A");
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: a place that comes back to the one saved last, after a change that
	/// the read-only mode kept unsaved, is not saved again.
	/// </summary>
	[Test]
	public async Task ViewState_Does_Not_Save_The_State_Saved_Last()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		await sut.ContainerLoadedAsync();

		DatasetEditorState saved = new()
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		sut.ViewState = saved;

		sut.IsReadOnly = true;

		sut.ViewState = new DatasetEditorState
		{
			TopRecordIndex = TopRecordIndex + 1,
			WithinRecordOffset = WithinRecordOffset
		};

		sut.IsReadOnly = false;

		// Act
		sut.ViewState = saved;

		// Assert
		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: once the editor is closed, a new place of the list is neither
	/// reported to the file nor saved.
	/// </summary>
	[Test]
	public async Task ViewState_Is_Not_Saved_After_The_Editor_Is_Closed()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		await sut.ContainerLoadedAsync();

		sut.Dispose();

		// Act
		sut.ViewState = new DatasetEditorState
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: before the records are read, a place of the list is neither reported
	/// to the file nor saved.
	/// </summary>
	[Test]
	public async Task ViewState_Is_Not_Saved_Before_The_Records_Are_Read()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		// Act
		sut.ViewState = new DatasetEditorState
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: when the contents could not be read, a place of the list is neither
	/// reported to the file nor saved.
	/// </summary>
	[Test]
	public async Task ViewState_Is_Not_Saved_When_The_Contents_Are_Unavailable()
	{
		// Arrange
		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			dbAccess
				.GetFileContentsAsync(Arg.Any<Guid>())
				.ThrowsAsync(new InvalidOperationException());

			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<FileContentsReader>()
				.As<IFileContentsReader>();

			builder
				.RegisterType<FileContentsOpener>()
				.As<IFileContentsOpener>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		await sut.ContainerLoadedAsync();

		// Act
		sut.ViewState = new DatasetEditorState
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		// Assert
		reported
			.Should()
			.BeNull();

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: in the read-only mode a new place of the list reaches the file but is
	/// not saved.
	/// </summary>
	[Test]
	public async Task ViewState_Reports_The_State_Without_Saving_It_In_The_ReadOnly_Mode()
	{
		// Arrange
		DatasetEditorState state = new()
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(setEditorStateCallback: x => reported = x));

		await sut.ContainerLoadedAsync();

		sut.IsReadOnly = true;

		// Act
		sut.ViewState = state;

		// Assert
		reported
			.Should()
			.NotBeNull();

		new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!)
			.Should()
			.Be(state);

		await dbAccess
			.DidNotReceive()
			.UpdateFileEditorStateAsync(Arg.Any<Guid>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="DatasetEditorViewModel.ViewState" />: a new place of the list is saved, and the file gets the same state.
	/// </summary>
	[Test]
	public async Task ViewState_Saves_The_State_With_The_File()
	{
		// Arrange
		DatasetEditorState state = new()
		{
			TopRecordIndex = TopRecordIndex,
			WithinRecordOffset = WithinRecordOffset
		};

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dbAccess);

			builder
				.RegisterType<EditorStateStore>()
				.As<IEditorStateStore>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();
		});

		using DatasetEditorViewModel sut = mock.Create<DatasetEditorViewModel>();

		string? reported = null;

		sut.Initialize(EmbeddedEditorSetupFactory.CreateSetup(
			fileId: Guid.NewGuid(),
			setEditorStateCallback: x => reported = x));

		await sut.ContainerLoadedAsync();

		// Act
		sut.ViewState = state;

		// Assert
		reported
			.Should()
			.NotBeNull();

		new SystemTextJsonSerializer().Deserialize<DatasetEditorState>(reported!)
			.Should()
			.Be(state);

		await dbAccess
			.Received(1)
			.UpdateFileEditorStateAsync(sut.FileId, reported!);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a group of value records with the values in their order.
	/// </summary>
	private static RecordsGroup CreateGroup(params string[] values)
	{
		RecordsGroup group = new();

		group.Children.AddRange(values.Select(static x => new ValueRecord
		{
			Value = x
		}));

		return group;
	}

	/// <summary>
	/// The commands that change the records, each case named after its command.
	/// </summary>
	private static IEnumerable<TestCaseData> EditCommands()
	{
		yield return Case(static x => x.AddGroupCommand, nameof(DatasetEditorViewModel.AddGroupCommand));

		yield return Case(static x => x.AddKeyValueCommand, nameof(DatasetEditorViewModel.AddKeyValueCommand));

		yield return Case(static x => x.AddValueCommand, nameof(DatasetEditorViewModel.AddValueCommand));

		yield return Case(static x => x.DeleteGroupCommand, nameof(DatasetEditorViewModel.DeleteGroupCommand));

		yield return Case(static x => x.DeleteKeyValueRecordCommand, nameof(DatasetEditorViewModel.DeleteKeyValueRecordCommand));

		yield return Case(static x => x.DeleteValueRecordCommand, nameof(DatasetEditorViewModel.DeleteValueRecordCommand));

		yield return Case(static x => x.EditKeyValueCommand, nameof(DatasetEditorViewModel.EditKeyValueCommand));

		yield return Case(static x => x.EditNoteCommand, nameof(DatasetEditorViewModel.EditNoteCommand));

		yield return Case(static x => x.EditValueCommand, nameof(DatasetEditorViewModel.EditValueCommand));

		yield return Case(
			static x => x.GroupExpandedCollapsedByUserCommand,
			nameof(DatasetEditorViewModel.GroupExpandedCollapsedByUserCommand));

		yield return Case(static x => x.RenameGroupCommand, nameof(DatasetEditorViewModel.RenameGroupCommand));

		static TestCaseData Case(Func<DatasetEditorViewModel, ICommand> command, string name)
		{
			return new TestCaseData(command).SetArgDisplayNames(name);
		}
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// A record the view model signals to the view.
	/// </summary>
	/// <param name="IsScroll">Whether the signal scrolls to the record; <c>false</c> for a highlight.</param>
	/// <param name="Record">Record the signal is about.</param>
	private sealed record Signal(bool IsScroll, DatasetRecordBase Record);
	#endregion
}
