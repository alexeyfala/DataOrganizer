using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Serilog;
using Serilog.Events;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Services;

/// <summary>
/// Tests of <see cref="ClipboardAutoClear" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardAutoClearTests
{
	#region Data
	/// <summary>
	/// Mirrors the service's internal pause before the next try of a clear that met a held clipboard.
	/// </summary>
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1.0);

	/// <summary>
	/// Mirrors the service's internal auto-clear timeout.
	/// </summary>
	private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: clears the clipboard once the timeout elapses and the ownership marker is still present.
	/// </summary>
	[Test]
	public async Task Arm_Clears_Clipboard_When_Still_Owned()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(Timeout);

		await scheduled!;

		// Assert
		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: a clear that meets a clipboard another program holds open is tried again
	/// each second until the clipboard is free.
	/// </summary>
	[Test]
	public async Task Arm_Clears_The_Clipboard_Once_It_Is_Free()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			Task held = Task.FromException(new ClipboardBusyException());

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			// Held twice, free at the third try.
			clipboard
				.ClearAsync()
				.Returns(held, held, Task.CompletedTask);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = scheduled!.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await scheduled;

		await clipboard
			.Received(3)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: leaves the clipboard alone when the ownership marker is gone (something else was copied).
	/// </summary>
	[Test]
	public async Task Arm_Does_Not_Clear_When_Ownership_Marker_Absent()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			// Something else was copied since.
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(false);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(Timeout);

		await scheduled!;

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: the clear frees the gate it shares with the log of the clipboard.
	/// </summary>
	[Test]
	public async Task Arm_Frees_The_Gate_After_The_Clear()
	{
		// Arrange
		FakeTimeProvider time = new();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder.RegisterInstance(gate);
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(Timeout);

		await scheduled!;

		// Assert
		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: a clear that fails for another reason than a held clipboard is not tried
	/// again and fails the countdown.
	/// </summary>
	[Test]
	public async Task Arm_Lets_Another_Failure_Out_Without_A_Retry()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new InvalidOperationException()));

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = scheduled!.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await FluentActions.Awaiting(() => scheduled!)
			.Should()
			.ThrowAsync<InvalidOperationException>();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: the tries that meet a clipboard another program holds open write one debug
	/// line for the whole hold.
	/// </summary>
	[Test]
	public async Task Arm_Logs_A_Hold_Once_While_It_Lasts()
	{
		// Arrange
		ILogger logger = Substitute.For<ILogger>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			logger
				.IsEnabled(LogEventLevel.Debug)
				.Returns(true);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance(logger);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(sut.Dispose);

		await Task.Run(() => time.Advance(RetryDelay));

		await scheduled!;

		// Assert
		logger
			.Received(1)
			.Debug(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: re-arming restarts the countdown from scratch.
	/// </summary>
	[Test]
	public async Task Arm_Restarts_Countdown_On_ReArm()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(TimeSpan.FromSeconds(10.0));

		// Re-arm before the first window elapses.
		sut.Arm();

		time.Advance(TimeSpan.FromSeconds(10.0));

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();

		// The second window now elapses.
		time.Advance(TimeSpan.FromSeconds(5.0));

		await scheduled!;

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Arm" />: the next try reads the ownership marker again and leaves content copied by
	/// something else in the meantime alone.
	/// </summary>
	[Test]
	public async Task Arm_Stops_Retrying_When_Something_Else_Is_Copied()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			// The secret at the first try, something else copied by the second.
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true, false);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = scheduled!.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await scheduled;

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Dispose" />: a pending countdown is cancelled and does not clear.
	/// </summary>
	[Test]
	public async Task Dispose_Cancels_Pending_Clear()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		sut.Dispose();

		await scheduled!;

		time.Advance(Timeout);

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.Dispose" />: the tries of a clear that meets a clipboard another program holds open
	/// stop.
	/// </summary>
	[Test]
	public async Task Dispose_Stops_The_Retries()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		Task? scheduled = null;

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			exceptionHandler.Watch(Arg.Do<Task>(task => scheduled = task));

			builder.RegisterInstance(clipboard);

			builder.RegisterInstance(exceptionHandler);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		// Act
		await Task.Run(sut.Dispose);

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = scheduled!.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await scheduled;

		await clipboard
			.Received(1)
			.ClearAsync();
	}
	#endregion
}
