using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.ContentSearch.Interfaces;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.ViewModels.ContentSearch;
using NSubstitute;
using Serilog;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="RecordMatchCommandsViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class RecordMatchCommandsViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: the key goes to the clipboard before the value, a
	/// hidden one read for the copy, marked as sensitive when the dataset is decrypted.
	/// </summary>
	[TestCase(EncryptionStatus.None, false, false)]
	[TestCase(EncryptionStatus.Decrypted, true, false)]
	[TestCase(EncryptionStatus.None, false, true)]
	[TestCase(EncryptionStatus.Decrypted, true, true)]
	public async Task CopyKeyValueCommand_Copies_The_Key_And_The_Value(
		EncryptionStatus status,
		bool isSensitive,
		bool isHidden)
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("needle");

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.CopyKeyValueCommand
			.ExecuteAsync(CreateRow(status, isHidden: isHidden));

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("key    needle", isSensitive);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: a copy that ends after the window is closed does not
	/// fail.
	/// </summary>
	[Test]
	public async Task CopyKeyValueCommand_Does_Not_Fail_When_The_Copy_Ends_After_Dispose()
	{
		// Arrange
		TaskCompletionSource<bool> written = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(written.Task);

			builder.RegisterInstance(clipboardWriter);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		Task copy = sut
			.CopyKeyValueCommand
			.ExecuteAsync(CreateRow());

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
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: the key and the value of the copied row are
	/// highlighted, and only when the clipboard took the text.
	/// </summary>
	[Test]
	public async Task CopyKeyValueCommand_Highlights_The_Row_Only_After_The_Write([Values] bool isWritten)
	{
		// Arrange
		KeyValueRowViewModel row = CreateRow();

		List<RecordRowViewModelBase> keys = [];

		List<RecordRowViewModelBase> values = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(isWritten);

			builder.RegisterInstance(clipboardWriter);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		using IDisposable keySubscription = sut
			.KeyHighlightSignal
			.Subscribe(keys.Add);

		using IDisposable valueSubscription = sut
			.ValueHighlightSignal
			.Subscribe(values.Add);

		// Act
		await sut
			.CopyKeyValueCommand
			.ExecuteAsync(row);

		// Assert
		keys
			.Should()
			.Equal(isWritten ? [row] : []);

		values
			.Should()
			.Equal(isWritten ? [row] : []);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyValueCommand" />: the hidden value is copied without its key, and only the
	/// value is highlighted.
	/// </summary>
	[Test]
	public async Task CopyValueCommand_Copies_And_Highlights_The_Value_Alone()
	{
		// Arrange
		KeyValueRowViewModel row = CreateRow(isHidden: true);

		List<RecordRowViewModelBase> keys = [];

		List<RecordRowViewModelBase> values = [];

		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(true);

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns("needle");

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		using IDisposable keySubscription = sut
			.KeyHighlightSignal
			.Subscribe(keys.Add);

		using IDisposable valueSubscription = sut
			.ValueHighlightSignal
			.Subscribe(values.Add);

		// Act
		await sut
			.CopyValueCommand
			.ExecuteAsync(row);

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("needle", isSensitive: false);

		keys
			.Should()
			.BeEmpty();

		values
			.Should()
			.Equal(row);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyValueCommand" />: a value whose contents are hidden while it is read is
	/// still copied as sensitive.
	/// </summary>
	[Test]
	public async Task CopyValueCommand_Keeps_The_Markers_When_The_Contents_Are_Hidden_Meanwhile()
	{
		// Arrange
		KeyValueRowViewModel row = CreateRow(EncryptionStatus.Decrypted, isHidden: true);

		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns(_ =>
				{
					row
						.Item
						.EncryptionStatus = EncryptionStatus.Encrypted;

					return "needle";
				});

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.CopyValueCommand
			.ExecuteAsync(row);

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("needle", isSensitive: true);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyValueCommand" />: a refused value leaves the clipboard as it is.
	/// </summary>
	[Test]
	public async Task CopyValueCommand_Writes_Nothing_Without_The_Value()
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			// NSubstitute would answer with an empty text.
			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns((string?)null);

			builder.RegisterInstance(clipboardWriter);

			builder.RegisterInstance(hiddenValueReader);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.CopyValueCommand
			.ExecuteAsync(CreateRow(isHidden: true));

		// Assert
		await clipboardWriter
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.OpenLinkCommand" />: a link that the system does not open stays out of the log,
	/// though the exception names it.
	/// </summary>
	[Test]
	public async Task OpenLinkCommand_Keeps_The_Link_Out_Of_The_Log()
	{
		// Arrange
		const string link = "https://example.com/secret";

		ILogger logger = Substitute.For<ILogger>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns(link);

			processLauncher
				.When(static x => x.OpenWithShell(link))
				.Throw(new Win32Exception($"An error occurred trying to start process '{link}'"));

			builder.RegisterInstance(hiddenValueReader);

			builder.RegisterInstance(logger);

			builder.RegisterInstance(processLauncher);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.OpenLinkCommand
			.ExecuteAsync(CreateRow(isHidden: true));

		string[] logged = [.. logger
			.ReceivedCalls()
			.SelectMany(static x => x.GetArguments())
			.SelectMany(static x => x as object?[] ?? [x])
			.Select(static x => $"{x}")];

		// Assert
		logged
			.Should()
			.NotBeEmpty();

		logged.Where(static x => x.Contains("secret", StringComparison.Ordinal))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.OpenLinkCommand" />: only a hidden value that is a link goes to the system: it
	/// would start anything else too, and the button of an open link follows it by itself.
	/// </summary>
	[TestCase("https://example.com/a b", true, 1)]
	[TestCase("file:///program", true, 0)]
	[TestCase("needle", true, 0)]
	[TestCase("https://example.com/a b", false, 0)]
	public async Task OpenLinkCommand_Opens_Only_A_Hidden_Link(
		string value,
		bool isHidden,
		int openings)
	{
		// Arrange
		IProcessLauncher processLauncher = Substitute.For<IProcessLauncher>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns(value);

			builder.RegisterInstance(hiddenValueReader);

			builder.RegisterInstance(processLauncher);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.OpenLinkCommand
			.ExecuteAsync(CreateRow(isHidden: isHidden));

		// Assert
		processLauncher
			.Received(openings)
			.OpenWithShell("https://example.com/a%20b");

		processLauncher.ReceivedCalls()
			.Should()
			.HaveCount(openings);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.PrepareAsync" />: a hidden value is asked for by its place, with the mark of a
	/// dataset edited after the search.
	/// </summary>
	[Test]
	public async Task PrepareAsync_Asks_For_The_Value_By_Its_Place([Values] bool isChanged)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using IStoredHiddenValue hiddenValue = Substitute.For<IStoredHiddenValue>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.PrepareAsync(new()
				{
					File = dataset,
					IsChanged = isChanged,
					Key = "key",
					Position = 7
				})
				.Returns(hiddenValue);

			builder.RegisterInstance(hiddenValueReader);

			// Nobody shows the dataset.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchResultsViewModel results = mock.Create<ContentSearchResultsViewModel>();

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		RecordRowViewModelBase row = AddRow(results, dataset);

		if (isChanged)
		{
			results.MarkChanged(dataset.Id);
		}

		// Act
		IStoredHiddenValue? prepared = await sut.PrepareAsync(row);

		// Assert
		prepared
			.Should()
			.BeSameAs(hiddenValue);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.PrepareAsync" />: nothing is read while an action goes on, nor for a value that
	/// the row shows.
	/// </summary>
	[TestCase(true, true)]
	[TestCase(false, false)]
	public async Task PrepareAsync_Reads_Nothing_During_An_Action_And_For_A_Shown_Value(bool isActionInProgress, bool isHidden)
	{
		// Arrange
		IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(hiddenValueReader));

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		sut.IsActionInProgress = isActionInProgress;

		// Act
		IStoredHiddenValue? prepared = await sut.PrepareAsync(CreateRow(isHidden: isHidden));

		// Assert
		prepared
			.Should()
			.BeNull();

		await hiddenValueReader
			.DidNotReceive()
			.PrepareAsync(Arg.Any<HiddenValueRequest>());
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.ToggleValueCommand" />: the value read by its place shows in the row, and the
	/// next press takes it out again.
	/// </summary>
	[Test]
	public async Task ToggleValueCommand_Opens_And_Hides_The_Value([Values] bool isChanged)
	{
		// Arrange
		FileDto dataset = ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(new()
				{
					File = dataset,
					IsChanged = isChanged,
					Key = "key",
					Position = 7
				})
				.Returns("needle");

			builder.RegisterInstance(hiddenValueReader);

			// Nobody shows the dataset.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchResultsViewModel results = mock.Create<ContentSearchResultsViewModel>();

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		sut.IsPanelOpen = true;

		RecordRowViewModelBase row = AddRow(results, dataset);

		if (isChanged)
		{
			results.MarkChanged(dataset.Id);
		}

		// Act
		await sut
			.ToggleValueCommand
			.ExecuteAsync(row);

		string? opened = row.Value;

		bool wasHidden = row.IsHidden;

		await sut
			.ToggleValueCommand
			.ExecuteAsync(row);

		// Assert
		opened
			.Should()
			.Be("needle");

		wasHidden
			.Should()
			.BeFalse();

		row.Value
			.Should()
			.BeNull();

		row.IsHidden
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.ToggleValueCommand" />: a value read while the panel closes or its row leaves
	/// the list does not get into the row.
	/// </summary>
	[Test]
	public async Task ToggleValueCommand_Opens_Nothing_Out_Of_Sight([Values] bool isPanelClosed)
	{
		// Arrange
		TaskCompletionSource<string?> read = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

			hiddenValueReader
				.ReadAsync(Arg.Any<HiddenValueRequest>())
				.Returns(read.Task);

			builder.RegisterInstance(hiddenValueReader);

			// Nobody shows the dataset.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchResultsViewModel results = mock.Create<ContentSearchResultsViewModel>();

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		sut.IsPanelOpen = true;

		RecordRowViewModelBase row = AddRow(results, ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset));

		Task toggle = sut
			.ToggleValueCommand
			.ExecuteAsync(row);

		if (isPanelClosed)
		{
			sut.IsPanelOpen = false;
		}
		else
		{
			// The row is still in the list: it leaves with those of the other objects a moment later.
			row
				.Item
				.EncryptionStatus = EncryptionStatus.Encrypted;
		}

		// Act
		read.SetResult("needle");

		await toggle;

		// Assert
		row.Value
			.Should()
			.BeNull();

		row.IsHidden
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.ToggleValueCommand" />: nothing is read while an action goes on, and a refused
	/// value stays hidden.
	/// </summary>
	[Test]
	public async Task ToggleValueCommand_Reads_Nothing_During_An_Action()
	{
		// Arrange
		IHiddenValueReader hiddenValueReader = Substitute.For<IHiddenValueReader>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hiddenValueReader);

			// Nobody shows the dataset.
			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>();
		});

		ContentSearchResultsViewModel results = mock.Create<ContentSearchResultsViewModel>();

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		sut.IsActionInProgress = true;

		sut.IsPanelOpen = true;

		RecordRowViewModelBase row = AddRow(results, ItemDtoFactory.CreateFileDto(kind: EntityKind.Dataset));

		// Act
		await sut
			.ToggleValueCommand
			.ExecuteAsync(row);

		// Assert
		await hiddenValueReader
			.DidNotReceive()
			.ReadAsync(Arg.Any<HiddenValueRequest>());

		row.IsHidden
			.Should()
			.BeTrue();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Adds a dataset with one hidden value to the results and returns the row of the value.
	/// </summary>
	private static RecordRowViewModelBase AddRow(ContentSearchResultsViewModel results, FileDto dataset)
	{
		results.Begin(TextQueryFactory.CreateTextQuery());

		results.Add(SearchResultFactory.CreateContentSearchReport(results: SearchResultFactory.CreateObjectSearchResult(
			dataset,
			matches: [SearchResultFactory.CreateRecordMatch(value: null, position: 7)])));

		return results
			.Rows
			.OfType<RecordRowViewModelBase>()
			.Single();
	}

	/// <summary>
	/// Creates the row of a record with a shown or a hidden value.
	/// </summary>
	private static KeyValueRowViewModel CreateRow(EncryptionStatus status = EncryptionStatus.None, bool isHidden = false)
	{
		return new(
			ItemDtoFactory.CreateFileDto(encryptionStatus: status),
			SearchResultFactory.CreateRecordMatch(value: isHidden ? null : "needle"),
			TextQueryFactory.CreateTextQuery());
	}
	#endregion
}
