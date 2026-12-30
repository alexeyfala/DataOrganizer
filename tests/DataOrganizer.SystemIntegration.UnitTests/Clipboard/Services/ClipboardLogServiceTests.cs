using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Helpers;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Messages;
using DataOrganizer.SystemIntegration.Clipboard.Models;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.UnitTests.Clipboard.TestHelpers;
using DataOrganizer.SystemIntegration.UnitTests.Clipboard.TestHelpers.Factories;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Services;

/// <summary>
/// Tests of <see cref="ClipboardLogService" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardLogServiceTests
{
	#region Data
	/// <summary>
	/// Name of the folder that holds the items of the clipboard.
	/// </summary>
	private const string FolderName = "dir";

	/// <summary>
	/// Path of the file on the clipboard.
	/// </summary>
	private static readonly string FilePath = TestPath.Combine(FolderName, "a.txt");

	/// <summary>
	/// Mirrors the internal pause of <see cref="ClipboardClearRetry" /> before the next try of a clear that met a held
	/// clipboard.
	/// </summary>
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: a disposed service leaves the system clipboard alone.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_After_DisposeAsync_Leaves_The_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(clipboard));

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.DisposeAsync();

		// Act
		await sut.ClearAllAsync();

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: the active highlight is cleared from a surviving pin.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Clears_Active_On_Surviving_Pinned()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("p", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry pinned = ClipboardEntryFactory.CreatePinnedTextEntry("p", [1]);

		sut
			.Entries
			.Add(pinned);

		// Restoring marks it active.
		await sut.RestoreAsync(pinned);

		// Act
		await sut.ClearAllAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be(pinned);

		pinned.IsActive
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: the system clipboard is emptied too, so the cleared content is not
	/// captured again.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Empties_The_System_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.ClearAllAsync();

		// Assert
		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: until the system clipboard is emptied, the next poll does not capture
	/// the cleared content still on it.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Keeps_The_Cleared_Payload_From_The_Next_Poll()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The clear of the system clipboard has not gone through: the content stays on it.
			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.ClearAllAsync();

		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: content copied after the last poll is left on the system clipboard.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Leaves_A_Payload_Copied_Since()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The poll sees one copy, the clear finds the next.
			clipboard
				.TryReadTextAsync()
				.Returns("a", "b");

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.ClearAllAsync();

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: once the system clipboard is emptied, the same content copied again
	/// is captured as new.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Lets_The_Same_Payload_Be_Captured_Again_After_The_Clear()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The content copied again before a poll sees the emptied clipboard.
			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.ClearAllAsync();

		await sut.PollOnceAsync();

		// Assert
		sut.Entries.OfType<ClipboardTextEntry>().Select(x => x.Text)
			.Should()
			.Equal("a");
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: pinned entries survive and Updated is raised.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Preserves_Pinned_And_Raises_Updated()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry pinned = ClipboardEntryFactory.CreatePinnedTextEntry("p", [1]);

		sut
			.Entries
			.Add(pinned);

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("u", [2]));

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.ClearAllAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be(pinned);

		received
			.Should()
			.Equal(ClipboardLogChangeKind.Updated);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: the change of the entry count is raised.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Raises_A_Count_Change()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		List<ClipboardLogEntryCountChangedMessage> received = messenger.CaptureCountChanges();

		// Act
		await sut.ClearAllAsync();

		// Assert
		received
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: clears entries and raises ClearedByUser.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Raises_ClearedByUser()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.ClearAllAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();

		received
			.Should()
			.Equal(ClipboardLogChangeKind.ClearedByUser);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearAllAsync" />: the clear waits while another operation holds the gate, and
	/// frees the gate when it is done.
	/// </summary>
	[Test]
	public async Task ClearAllAsync_Runs_While_It_Holds_The_Gate()
	{
		// Arrange
		TaskCompletionSource held = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			gate
				.WaitAsync()
				.Returns(held.Task);

			builder.RegisterInstance(gate);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		Task clearing = sut.ClearAllAsync();

		bool wasDoneWhileHeld = clearing.IsCompleted;

		held.SetResult();

		await clearing;

		// Assert
		wasDoneWhileHeld
			.Should()
			.BeFalse();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearEntriesAsync" />: the system clipboard keeps its content.
	/// </summary>
	[Test]
	public async Task ClearEntriesAsync_Leaves_The_System_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.ClearEntriesAsync();

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearEntriesAsync" />: the content left on the system clipboard is captured again once
	/// the logging resumes.
	/// </summary>
	[Test]
	public async Task ClearEntriesAsync_Lets_The_Same_Payload_Be_Captured_Again()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.ClearEntriesAsync();

		await sut.PollOnceAsync();

		// Assert
		sut.Entries.OfType<ClipboardTextEntry>().Select(x => x.Text)
			.Should()
			.Equal("a");
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearEntriesAsync" />: clears entries and raises ClearedOnStop.
	/// </summary>
	[Test]
	public async Task ClearEntriesAsync_Raises_ClearedOnStop()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.ClearEntriesAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();

		received
			.Should()
			.Equal(ClipboardLogChangeKind.ClearedOnStop);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.ClearEntriesAsync" />: stopping removes the pinned entries too.
	/// </summary>
	[Test]
	public async Task ClearEntriesAsync_Removes_Pinned_Entries()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreatePinnedTextEntry("p", [1]));

		// Act
		await sut.ClearEntriesAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.DisposeAsync" />: a clear of the system clipboard that waits for a clipboard another
	/// program holds open stops trying.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Stops_A_Pending_Clear()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.TryReadTextAsync()
				.Returns("a");

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		await sut.ClearAllAsync();

		// Act
		await Task.Run(() => sut.DisposeAsync().AsTask());

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		// The cancelled run ends on the thread pool.
		await scheduled!.WithHangLimitAsync();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.DisposeAsync" />: disposing waits for an operation that holds the gate, and frees
	/// the gate when it is done.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Waits_For_A_Running_Operation()
	{
		// Arrange
		TaskCompletionSource held = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			gate
				.WaitAsync()
				.Returns(held.Task);

			builder.RegisterInstance(gate);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		ValueTask disposing = sut.DisposeAsync();

		bool wasDoneWhileHeld = disposing.IsCompleted;

		held.SetResult();

		await disposing;

		// Assert
		wasDoneWhileHeld
			.Should()
			.BeFalse();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.StartAsync" /> / <see cref="ClipboardLogService.DisposeAsync" />:
	/// the running flag toggles around the loop's lifetime, and the disposal ends only once the loop has ended.
	/// </summary>
	[Test]
	public async Task IsRunning_Toggles_With_Start_And_Dispose()
	{
		// Arrange
		TaskCompletionSource<bool> held = new();

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The poll under way stays on its first read, so the loop cannot end before the test lets it.
			clipboard
				.ContainsSensitivityMarkerAsync()
				.Returns(held.Task);

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.StartAsync();

		bool isRunningAfterStart = sut.IsRunning;

		await PassPollIntervalAsync(time);

		// Act
		ValueTask disposing = sut.DisposeAsync();

		bool wasDoneWhileThePollLasted = disposing.IsCompleted;

		held.SetResult(false);

		await disposing;

		// Assert
		isRunningAfterStart
			.Should()
			.BeTrue();

		wasDoneWhileThePollLasted
			.Should()
			.BeFalse();

		sut.IsRunning
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.Merge" />: the entries go to the history.
	/// </summary>
	[Test]
	public void Merge_Hands_The_Entries_To_The_History()
	{
		// Arrange
		ClipboardLogEntryBase[] entries = [ClipboardEntryFactory.CreateTextEntry("a", [1])];

		IClipboardHistory history = Substitute.For<IClipboardHistory>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(history));

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		sut.Merge(entries);

		// Assert
		history
			.Received(1)
			.Merge(entries);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the marked echo of restored files that the clipboard hands back in
	/// another form takes the place of the restored entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_After_A_Restore_Rebaselines_The_Marked_Files()
	{
		// Arrange
		ClipboardFilesEntry restored = ClipboardEntryFactory.CreateFilesEntry();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetFilesAsync(restored.FileSystemEntries, isRestored: true)
				.Returns(true);

			// The restored files come back marked, under a hash of their own.
			clipboard
				.ContainsRestoreMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadFilesAsync()
				.Returns([new ClipboardFileSystemEntry(FilePath, IsFolder: false)]);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(restored);

		await sut.RestoreAsync(restored);

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.NotBeSameAs(restored);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the marked echo of a restored image that the clipboard hands back in
	/// another form takes the place of the restored entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_After_A_Restore_Rebaselines_The_Marked_Image()
	{
		// Arrange
		ClipboardImageEntry restored = ClipboardEntryFactory.CreateImageEntry(ImageFactory.CreatePng());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetImageAsync(restored.OriginalPng!, isRestored: true)
				.Returns(true);

			// The restored image comes back marked, under a hash of its own.
			clipboard
				.ContainsRestoreMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadImagePngAsync()
				.Returns(ImageFactory.CreatePng());

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(restored);

		await sut.RestoreAsync(restored);

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.NotBeSameAs(restored);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the marked echo of a restored text that the clipboard hands back in
	/// another form takes the place of the restored entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_After_A_Restore_Rebaselines_The_Marked_Text()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("restored", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			// The restored text comes back marked, under a hash of its own.
			clipboard
				.ContainsRestoreMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadTextAsync()
				.Returns("restored");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry restored = ClipboardEntryFactory.CreateTextEntry("restored", [1]);

		sut
			.Entries
			.Add(restored);

		await sut.RestoreAsync(restored);

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.NotBeSameAs(restored);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: a secret copied right after a restore, before the clipboard hands the
	/// restored entry back, is skipped, and the restored entry stays.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_After_A_Restore_Skips_A_Secret_Copied_Over_It()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// A password manager put its secret over the restored entry.
			clipboard
				.ContainsSensitivityMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadTextAsync()
				.Returns("super-secret");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry restored = ClipboardEntryFactory.CreateTextEntry("restored", [1]);

		sut
			.Entries
			.Add(restored);

		await sut.RestoreAsync(restored);

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be(restored);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: once a restored pin is cleared with the rest of the history, the next
	/// copy is added below it instead of taking its place.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_After_ClearAllAsync_Adds_The_Next_Copy_Below_A_Restored_Pin()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The emptied clipboard reads empty first, then holds the next copy.
			clipboard
				.TryReadTextAsync()
				.Returns((string?)null, "next");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry pinned = ClipboardEntryFactory.CreatePinnedTextEntry("pinned", [1]);

		sut
			.Entries
			.Add(pinned);

		await sut.RestoreAsync(pinned, keepPosition: true);

		await sut.ClearAllAsync();

		// Act
		await sut.PollOnceAsync();

		await sut.PollOnceAsync();

		// Assert
		sut.Entries.OfType<ClipboardTextEntry>().Select(x => x.Text)
			.Should()
			.Equal("pinned", "next");

		pinned.IsPinned
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: a text that is a whole link is captured as a link entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_A_Link_As_A_Link_Entry()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns(" https://example.com/page ");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardUrlEntry>()
			.Which
			.Url
			.Should()
			.Be("https://example.com/page");
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: a text that looks like a secret is captured as a sensitive entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_A_Secret_As_A_Sensitive_Entry()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns("Xk7#pQ2!mZ");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.IsSensitive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: an image is captured with its PNG and the hash of the PNG, as
	/// the active entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_An_Image()
	{
		// Arrange
		byte[] png = ImageFactory.CreatePng();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadImagePngAsync()
				.Returns(png);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		ClipboardImageEntry entry = sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardImageEntry>()
			.Subject;

		entry.OriginalPng
			.Should()
			.Equal(png);

		entry.Hash
			.Should()
			.Equal(ClipboardPayloadHasher.HashImage(png));

		entry.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: plain text is captured as the active text entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_Text_Entry()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns("hello");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		ClipboardTextEntry entry = sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardTextEntry>()
			.Subject;

		entry.Text
			.Should()
			.Be("hello");

		entry.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: files and folders are captured in the order the clipboard gives
	/// them, with the hash of the list, as the active entry.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_The_Files()
	{
		// Arrange
		ClipboardFileSystemEntry[] entries =
		[
			new(TestPath.Combine(FolderName, "sub"), IsFolder: true),
			new(FilePath, IsFolder: false)
		];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadFilesAsync()
				.Returns(entries);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		ClipboardFilesEntry entry = sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardFilesEntry>()
			.Subject;

		entry.FileSystemEntries
			.Should()
			.Equal(entries);

		entry.Hash
			.Should()
			.Equal(ClipboardPayloadHasher.HashFiles(entries));

		entry.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the HTML and the RTF of a text go into its entry and its hash.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Captures_The_Html_And_Rtf_Of_A_Text()
	{
		// Arrange
		const string html = "<b>hello</b>";

		const string rtf = @"{\rtf1 hello}";

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns("hello");

			clipboard
				.TryReadHtmlAsync()
				.Returns(html);

			clipboard
				.TryReadRtfAsync()
				.Returns(rtf);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		ClipboardTextEntry entry = sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.BeOfType<ClipboardTextEntry>()
			.Subject;

		entry.Html
			.Should()
			.Be(html);

		entry.Rtf
			.Should()
			.Be(rtf);

		entry.Hash
			.Should()
			.Equal(ClipboardPayloadHasher.HashText("hello", html, rtf));
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: an emptied clipboard drops the active highlight.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Clears_Active_When_Clipboard_Emptied()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		// The entry was on the clipboard; the clipboard now holds nothing capturable.
		sut
			.Entries
			.Add(entry);

		entry.IsActive = true;

		// Act
		await sut.PollOnceAsync();

		// Assert
		entry.IsActive
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: a clipboard another program holds open is not taken for an empty
	/// one, and the history stays as it is.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Leaves_The_History_While_The_Clipboard_Is_Held()
	{
		// Arrange
		IClipboardHistory history = Substitute.For<IClipboardHistory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns(Task.FromException<string?>(new ClipboardBusyException()));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(history);

			// A clear posted by mistake would reach the history only through a dispatcher that runs it.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		history
			.DidNotReceive()
			.HandleClipboardCleared();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: a read that fails for another reason than a held clipboard is
	/// logged as an error.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Logs_A_Failed_Read_As_An_Error()
	{
		// Arrange
		ILogger logger = Substitute.For<ILogger>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.TryReadTextAsync()
				.Returns(Task.FromException<string?>(new InvalidOperationException()));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(logger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		logger
			.Received(1)
			.Error(Arg.Any<InvalidOperationException>(), Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the polls that find the clipboard held open by another program
	/// write one debug line for each series of them, and no error.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Logs_Each_Series_Of_Holds_Once()
	{
		// Arrange
		ILogger logger = Substitute.For<ILogger>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			Task<string?> held = Task.FromException<string?>(new ClipboardBusyException());

			// Two polls meet the hold, the third finds the clipboard free, the fourth meets a new hold.
			clipboard
				.TryReadTextAsync()
				.Returns(held, held, Task.FromResult<string?>(null), held);

			logger
				.IsEnabled(LogEventLevel.Debug)
				.Returns(true);

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(logger);

			// The free poll posts the clear of the highlight.
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		await sut.PollOnceAsync();

		await sut.PollOnceAsync();

		await sut.PollOnceAsync();

		// Assert
		logger
			.Received(2)
			.Debug(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());

		logger
			.DidNotReceive()
			.Error(Arg.Any<Exception>(), Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: the poll tick waits while another operation holds the gate, and
	/// frees the gate when it is done.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Runs_While_It_Holds_The_Gate()
	{
		// Arrange
		TaskCompletionSource held = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			gate
				.WaitAsync()
				.Returns(held.Task);

			builder.RegisterInstance(gate);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		Task polling = sut.PollOnceAsync();

		bool wasDoneWhileHeld = polling.IsCompleted;

		held.SetResult();

		await polling;

		// Assert
		wasDoneWhileHeld
			.Should()
			.BeFalse();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: an image marked as a secret is skipped.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Skips_A_Sensitive_Image()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.ContainsSensitivityMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadImagePngAsync()
				.Returns(ImageFactory.CreatePng());

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: content marked as a secret is skipped.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Skips_Sensitive_Content()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.ContainsSensitivityMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadTextAsync()
				.Returns("super-secret");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.PollOnceAsync" />: files marked as a secret are skipped.
	/// </summary>
	[Test]
	public async Task PollOnceAsync_Skips_Sensitive_Files()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.ContainsSensitivityMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadFilesAsync()
				.Returns([new ClipboardFileSystemEntry(FilePath, IsFolder: false)]);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: a disposed service keeps the entry.
	/// </summary>
	[Test]
	public async Task RemoveAsync_After_DisposeAsync_Keeps_The_Entry()
	{
		// Arrange
		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(entry);

		await sut.DisposeAsync();

		// Act
		await sut.RemoveAsync(entry);

		// Assert
		sut.Entries
			.Should()
			.Equal(entry);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: until the system clipboard is emptied, the next poll does not capture
	/// the removed content still on it.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Keeps_The_Removed_Payload_From_The_Next_Poll()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The clear of the system clipboard has not gone through: the content stays on it.
			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.PollOnceAsync();

		// Act
		await sut.RemoveAsync(sut.Entries[0]);

		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: a missing entry is a no-op and raises no notification.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Missing_Entry_Is_NoOp()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.RemoveAsync(ClipboardEntryFactory.CreateTextEntry("absent", [9]));

		// Assert
		sut.Entries
			.Should()
			.ContainSingle();

		received
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: removing the active entry empties the system clipboard.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Of_Active_Entry_Empties_System_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.TryReadTextAsync()
				.Returns("a");

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// The poll makes the content of the system clipboard the active entry.
		await sut.PollOnceAsync();

		// Act
		await sut.RemoveAsync(sut.Entries[0]);

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: after removing the active entry the emptied clipboard
	/// is not re-captured by the next poll tick.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Of_Active_Entry_Is_Not_Recaptured_By_Next_Poll()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		sut
			.Entries
			.Add(entry);

		entry.IsActive = true;

		// Act (the content is gone from the clipboard, so the poll sees nothing capturable).
		await sut.RemoveAsync(entry);

		await sut.PollOnceAsync();

		// Assert
		sut.Entries
			.Should()
			.BeEmpty();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: removing a non-active entry leaves the system clipboard intact.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Of_Inactive_Entry_Leaves_System_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry active = ClipboardEntryFactory.CreateTextEntry("active", [1]);

		ClipboardTextEntry old = ClipboardEntryFactory.CreateTextEntry("old", [2]);

		// The newest entry is the active one; "old" sits below it and is not on the system clipboard.
		sut
			.Entries
			.Add(active);

		sut
			.Entries
			.Add(old);

		active.IsActive = true;

		// Act
		await sut.RemoveAsync(old);

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be(active);

		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: the change of the entry count is raised.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Raises_A_Count_Change()
	{
		// Arrange
		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(entry);

		List<ClipboardLogEntryCountChangedMessage> received = messenger.CaptureCountChanges();

		// Act
		await sut.RemoveAsync(entry);

		// Assert
		received
			.Should()
			.ContainSingle();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: a pinned entry is removed and Updated is raised.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Removes_Pinned_Entry_And_Raises_Updated()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry pinned = ClipboardEntryFactory.CreatePinnedTextEntry("p", [1]);

		sut
			.Entries
			.Add(pinned);

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("u", [2]));

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.RemoveAsync(pinned);

		// Assert
		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Hash[0]
			.Should()
			.Be(2);

		received
			.Should()
			.Contain(ClipboardLogChangeKind.Updated);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RemoveAsync" />: the removal waits while another operation holds the gate, and
	/// frees the gate when it is done.
	/// </summary>
	[Test]
	public async Task RemoveAsync_Runs_While_It_Holds_The_Gate()
	{
		// Arrange
		TaskCompletionSource held = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			gate
				.WaitAsync()
				.Returns(held.Task);

			builder.RegisterInstance(gate);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		Task removing = sut.RemoveAsync(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		bool wasDoneWhileHeld = removing.IsCompleted;

		held.SetResult();

		await removing;

		// Assert
		wasDoneWhileHeld
			.Should()
			.BeFalse();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: a disposed service leaves the system clipboard alone.
	/// </summary>
	[Test]
	public async Task RestoreAsync_After_DisposeAsync_Leaves_The_Clipboard()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(clipboard));

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.DisposeAsync();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		// Assert
		await clipboard.DidNotReceive().SetTextAsync(
			Arg.Any<string>(),
			Arg.Any<string?>(),
			Arg.Any<string?>(),
			Arg.Any<bool>(),
			Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: restoring a sensitive entry arms the auto-clear.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Arms_AutoClear_For_Sensitive_Entry()
	{
		// Arrange
		const string secret = "Xk7#pQ2!mZ";

		IClipboardAutoClear autoClear = Substitute.For<IClipboardAutoClear>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync(secret, html: null, rtf: null, isSensitive: true, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(autoClear);

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry(secret, isSensitive: true));

		// Assert
		autoClear
			.Received(1)
			.Arm();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: restoring a non-sensitive entry does not arm the auto-clear.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Does_Not_Arm_AutoClear_For_Non_Sensitive_Entry()
	{
		// Arrange
		const string text = "just some text";

		IClipboardAutoClear autoClear = Substitute.For<IClipboardAutoClear>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The text reaches the clipboard, so only its kind keeps the auto-clear off.
			clipboard
				.SetTextAsync(text, html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(autoClear);

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry(text));

		// Assert
		autoClear
			.DidNotReceive()
			.Arm();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: a sensitive entry the clipboard refuses does not arm the auto-clear.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Does_Not_Arm_AutoClear_When_The_Write_Fails()
	{
		// Arrange
		const string secret = "Xk7#pQ2!mZ";

		IClipboardAutoClear autoClear = Substitute.For<IClipboardAutoClear>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The clipboard refuses the text.
			clipboard
				.SetTextAsync(secret, html: null, rtf: null, isSensitive: true, isRestored: true)
				.Returns(false);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(autoClear);

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry(secret, isSensitive: true));

		// Assert
		autoClear
			.DidNotReceive()
			.Arm();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: an entry the clipboard refused stays where it was, and the payload
	/// left on the clipboard with a restore marker is taken as a new entry, not as the echo of the refused one.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Leaves_A_Refused_Entry_In_Place()
	{
		// Arrange
		const string leftText = "left";

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			// The clipboard refuses the entry and keeps an earlier restored text with its marker.
			clipboard
				.SetTextAsync("target", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(false);

			clipboard
				.ContainsRestoreMarkerAsync()
				.Returns(true);

			clipboard
				.TryReadTextAsync()
				.Returns(leftText);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry other = ClipboardEntryFactory.CreateTextEntry("other", [1]);

		ClipboardTextEntry target = ClipboardEntryFactory.CreateTextEntry("target", [2]);

		sut
			.Entries
			.Add(other);

		sut
			.Entries
			.Add(target);

		// Act
		await sut.RestoreAsync(target);

		await sut.PollOnceAsync();

		// Assert
		target.IsActive
			.Should()
			.BeFalse();

		sut.Entries.Select(static x => ((ClipboardTextEntryBase)x).Text)
			.Should()
			.Equal(leftText, "other", "target");
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: a sensitive text goes back to the clipboard marked as a secret.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Marks_A_Sensitive_Text_As_Secret_On_The_Clipboard()
	{
		// Arrange
		const string secret = "Xk7#pQ2!mZ";

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry(secret, isSensitive: true));

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(secret, html: null, rtf: null, isSensitive: true, isRestored: true);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: the restored entry becomes the active one.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Marks_Entry_Active()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("target", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry other = ClipboardEntryFactory.CreateTextEntry("other", [1]);

		ClipboardTextEntry target = ClipboardEntryFactory.CreateTextEntry("target", [2]);

		sut
			.Entries
			.Add(other);

		sut
			.Entries
			.Add(target);

		// Act
		await sut.RestoreAsync(target);

		// Assert
		target.IsActive
			.Should()
			.BeTrue();

		other.IsActive
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: moves the entry to the top and raises Updated.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Moves_To_Top_And_Raises_Updated()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("target", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry target = ClipboardEntryFactory.CreateTextEntry("target", [2]);

		sut
			.Entries
			.Add(ClipboardEntryFactory.CreateTextEntry("other", [1]));

		sut
			.Entries
			.Add(target);

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act
		await sut.RestoreAsync(target);

		// Assert
		sut.Entries[0]
			.Should()
			.Be(target);

		received
			.Should()
			.Contain(ClipboardLogChangeKind.Updated);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: a files entry without files writes nothing, so it is not marked.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Of_A_Files_Entry_Without_Files_Marks_Nothing()
	{
		// Arrange
		ClipboardFilesEntry entry = ClipboardEntryFactory.CreateFilesEntry(entries: []);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		sut
			.Entries
			.Add(entry);

		// Act
		await sut.RestoreAsync(entry);

		// Assert
		entry.IsActive
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: restoring the top entry raises no notification.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Of_Top_Entry_Raises_No_Notification()
	{
		// Arrange
		IMessenger messenger = new WeakReferenceMessenger();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("top", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(messenger);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry top = ClipboardEntryFactory.CreateTextEntry("top", [1]);

		sut
			.Entries
			.Add(top);

		List<ClipboardLogChangeKind> received = messenger.CaptureChanges();

		// Act (the entry is already at index 0).
		await sut.RestoreAsync(top);

		// Assert
		received
			.Should()
			.BeEmpty();

		sut.Entries
			.Should()
			.ContainSingle()
			.Which
			.Should()
			.Be(top);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: an image goes back to the clipboard as its PNG.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Puts_An_Image_On_The_Clipboard()
	{
		// Arrange
		byte[] png = ImageFactory.CreatePng();

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateImageEntry(png));

		// Assert
		await clipboard
			.Received(1)
			.SetImageAsync(png, isRestored: true);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: the files and folders of an entry go back to the clipboard.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Puts_The_Files_On_The_Clipboard()
	{
		// Arrange
		ClipboardFilesEntry entry = ClipboardEntryFactory.CreateFilesEntry();

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(entry);

		// Assert
		await clipboard
			.Received(1)
			.SetFilesAsync(entry.FileSystemEntries, isRestored: true);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: a text goes back to the clipboard with its HTML and RTF.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Puts_The_Html_And_Rtf_Of_A_Text_On_The_Clipboard()
	{
		// Arrange
		const string html = "<b>hello</b>";

		const string rtf = @"{\rtf1 hello}";

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry("hello", html: html, rtf: rtf));

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync("hello", html, rtf, isSensitive: false, isRestored: true);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: restoring a link puts its text back on the clipboard.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Puts_The_Text_Of_A_Link_On_The_Clipboard()
	{
		// Arrange
		const string url = "https://example.com/page";

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.RestoreAsync(ClipboardEntryFactory.CreateUrlEntry(url, [1]));

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(url, html: null, rtf: null, isSensitive: false, isRestored: true);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: the restore waits while another operation holds the gate, and
	/// frees the gate when it is done.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Runs_While_It_Holds_The_Gate()
	{
		// Arrange
		TaskCompletionSource held = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			gate
				.WaitAsync()
				.Returns(held.Task);

			builder.RegisterInstance(gate);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		Task restoring = sut.RestoreAsync(ClipboardEntryFactory.CreateTextEntry("a", [1]));

		bool wasDoneWhileHeld = restoring.IsCompleted;

		held.SetResult();

		await restoring;

		// Assert
		wasDoneWhileHeld
			.Should()
			.BeFalse();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: an entry of any kind the clipboard did not take stays unmarked, and
	/// a toast tells of it, the files that are gone apart from a refusal.
	/// </summary>
	[Test]
	public async Task RestoreAsync_Shows_A_Toast_For_An_Unwritten_Entry()
	{
		// Arrange
		List<string> toasts = [];

		ClipboardLogEntryBase[] entries =
		[
			ClipboardEntryFactory.CreateTextEntry("text", [1]),
			ClipboardEntryFactory.CreateImageEntry(ImageFactory.CreatePng(), [2]),
			ClipboardEntryFactory.CreateFilesEntry()
		];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The clipboard takes no write: a substitute answers false.
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			IToastNotifier toastNotifier = Substitute.For<IToastNotifier>();

			toastNotifier.ShowToast(Arg.Do<string>(toasts.Add));

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(toastNotifier);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		foreach (ClipboardLogEntryBase entry in entries)
		{
			sut
				.Entries
				.Add(entry);
		}

		// Act
		foreach (ClipboardLogEntryBase entry in entries)
		{
			await sut.RestoreAsync(entry);
		}

		// Assert
		entries
			.Should()
			.OnlyContain(static x => !x.IsActive);

		toasts
			.Should()
			.HaveCount(3);

		toasts[1]
			.Should()
			.Be(toasts[0]);

		toasts[2]
			.Should()
			.NotBe(toasts[0]);
	}

	/// <summary>
	/// <see cref="ClipboardLogService.RestoreAsync" />: keeping the position only highlights the entry, it does not move.
	/// </summary>
	[Test]
	public async Task RestoreAsync_With_KeepPosition_Marks_Active_Without_Moving()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.SetTextAsync("target", html: null, rtf: null, isSensitive: false, isRestored: true)
				.Returns(true);

			builder
				.RegisterType<ClipboardHistory>()
				.As<IClipboardHistory>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(clipboard);
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		ClipboardTextEntry first = ClipboardEntryFactory.CreateTextEntry("first", [1]);

		ClipboardTextEntry target = ClipboardEntryFactory.CreateTextEntry("target", [2]);

		sut
			.Entries
			.Add(first);

		sut
			.Entries
			.Add(target);

		// Act
		await sut.RestoreAsync(target, keepPosition: true);

		// Assert
		sut.Entries[1]
			.Should()
			.Be(target);

		target.IsActive
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.StartAsync" />: a disposed service does not start.
	/// </summary>
	[Test]
	public async Task StartAsync_After_Dispose_Does_Not_Run()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<InlineDispatcherAccessor>()
			.As<IDispatcherAccessor>());

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.DisposeAsync();

		// Act
		await sut.StartAsync();

		// Assert
		sut.IsRunning
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.StartAsync" />: the loop reads the clipboard once per interval.
	/// </summary>
	[Test]
	public async Task StartAsync_Polls_The_Clipboard_On_Each_Interval()
	{
		// Arrange
		FakeTimeProvider time = new();

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(clipboard);

			builder.RegisterInstance<TimeProvider>(time);

			// The test disposes it within the limit: the container would wait forever for a loop that does not end.
			builder
				.RegisterType<ClipboardLogService>()
				.ExternallyOwned();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		await sut.StartAsync();

		await PassPollIntervalAsync(time);

		await PassPollIntervalAsync(time);

		// Assert
		await clipboard
			.Received(2)
			.ContainsSensitivityMarkerAsync();

		await sut
			.DisposeAsync()
			.AsTask()
			.WithHangLimitAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.StartAsync" />: a second start while the loop runs starts no second loop.
	/// </summary>
	[Test]
	public async Task StartAsync_Twice_Runs_One_Loop()
	{
		// Arrange
		FakeTimeProvider time = new();

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(clipboard);

			builder.RegisterInstance<TimeProvider>(time);

			// The test disposes it within the limit: the container would wait forever for a loop that does not end.
			builder
				.RegisterType<ClipboardLogService>()
				.ExternallyOwned();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.StartAsync();

		// Act
		await sut.StartAsync();

		await PassPollIntervalAsync(time);

		// Assert
		await clipboard
			.Received(1)
			.ContainsSensitivityMarkerAsync();

		await sut
			.DisposeAsync()
			.AsTask()
			.WithHangLimitAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.Stop" />: the loop reads the clipboard no more.
	/// </summary>
	[Test]
	public async Task Stop_Ends_The_Loop()
	{
		// Arrange
		FakeTimeProvider time = new();

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(clipboard);

			builder.RegisterInstance<TimeProvider>(time);

			// The test disposes it within the limit: the container would wait forever for a loop that does not end.
			builder
				.RegisterType<ClipboardLogService>()
				.ExternallyOwned();
		});

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		await sut.StartAsync();

		// Act
		await Task.Run(sut.Stop);

		await PassPollIntervalAsync(time);

		// Assert
		await clipboard
			.DidNotReceive()
			.ContainsSensitivityMarkerAsync();

		await sut
			.DisposeAsync()
			.AsTask()
			.WithHangLimitAsync();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.Stop" />: stopping without a running loop is a no-op.
	/// </summary>
	[Test]
	public void Stop_Without_Start_Is_NoOp()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder => builder
			.RegisterType<InlineDispatcherAccessor>()
			.As<IDispatcherAccessor>());

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		Action act = sut.Stop;

		// Assert
		act
			.Should()
			.NotThrow();
	}

	/// <summary>
	/// <see cref="ClipboardLogService.TogglePin" />: the entry goes to the history.
	/// </summary>
	[Test]
	public void TogglePin_Hands_The_Entry_To_The_History()
	{
		// Arrange
		ClipboardTextEntry entry = ClipboardEntryFactory.CreateTextEntry("a", [1]);

		IClipboardHistory history = Substitute.For<IClipboardHistory>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(history));

		ClipboardLogService sut = mock.Create<ClipboardLogService>();

		// Act
		sut.TogglePin(entry);

		// Assert
		history
			.Received(1)
			.TogglePin(entry);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Moves <paramref name="time" /> one poll interval on a pool thread, so the woken loop finishes its tick first.
	/// </summary>
	private static Task PassPollIntervalAsync(FakeTimeProvider time) => Task.Run(() => time.Advance(ClipboardLogService.PollInterval));
	#endregion
}
