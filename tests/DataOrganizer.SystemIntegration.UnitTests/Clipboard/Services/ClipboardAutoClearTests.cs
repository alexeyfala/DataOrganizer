using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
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
	/// Mirrors the internal pause of <see cref="ClipboardClearRetry" /> before the next try of a clear that met a held
	/// clipboard.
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(Timeout);

		await scheduled!.WithHangLimitAsync();

		// Assert
		await clipboard
			.Received(1)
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		// Act
		sut.Arm();

		time.Advance(Timeout);

		await scheduled!.WithHangLimitAsync();

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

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

		await scheduled!.WithHangLimitAsync();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.DisposeAsync" />: an exit before the timeout clears the secret at once, and the
	/// countdown clears nothing more.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Clears_A_Secret_Left_Before_The_Timeout()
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		sut.Arm();

		// Act
		await sut.DisposeAsync();

		await Task.Run(() => time.Advance(Timeout));

		// Assert
		// The cancelled run ends on the thread pool.
		await scheduled!.WithHangLimitAsync();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.DisposeAsync" />: once the countdown has cleared the clipboard, the exit leaves it alone.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Leaves_The_Clipboard_After_The_Countdown_Ended()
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		sut.Arm();

		time.Advance(Timeout);

		await scheduled!.WithHangLimitAsync();

		// Act
		await sut.DisposeAsync();

		// Assert
		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.DisposeAsync" />: a clear on exit that fails for another reason than a held clipboard
	/// lets the exit go on.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Lets_The_Exit_Go_On_When_The_Clear_Fails()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new InvalidOperationException()));

			builder.RegisterInstance(clipboard);

			// The countdown waits on a timer.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();

			builder
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		sut.Arm();

		// Act
		Task disposing = sut
			.DisposeAsync()
			.AsTask();

		// Assert
		await FluentActions.Awaiting(() => disposing)
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="ClipboardAutoClear.DisposeAsync" />: the tries of a clear that meets a clipboard another program holds open
	/// stop after one more try on exit, and the refused exit try lets the exit go on.
	/// </summary>
	[Test]
	public async Task DisposeAsync_Stops_The_Retries()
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
				.RegisterType<ClipboardClearRetry>()
				.As<IClipboardClearRetry>();

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardAutoClear sut = mock.Create<ClipboardAutoClear>();

		sut.Arm();

		await Task.Run(() => time.Advance(Timeout));

		// Act
		await Task.Run(() => sut.DisposeAsync().AsTask());

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		// The cancelled run ends on the thread pool.
		await scheduled!.WithHangLimitAsync();

		// The try at the timeout and the one on exit.
		await clipboard
			.Received(2)
			.ClearAsync();
	}
	#endregion
}
