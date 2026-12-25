using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.SystemIntegration.Clipboard.Exceptions;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Serilog;
using Serilog.Events;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Services;

/// <summary>
/// Tests of <see cref="ClipboardClearRetry" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardClearRetryTests
{
	#region Data
	/// <summary>
	/// Name of the clear in the log line of a hold.
	/// </summary>
	private const string ClearName = "Clear";

	/// <summary>
	/// Mirrors the service's internal pause before the next try of a clear that met a held clipboard.
	/// </summary>
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ClipboardClearRetry.ClearOnceAsync" />: the clipboard is cleared while the condition holds.
	/// </summary>
	[Test]
	public async Task ClearOnceAsync_Clears_When_Due()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(_ =>
		{
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		await sut.ClearOnceAsync(clipboard.ContainsOwnershipMarkerAsync, clipboard.ClearAsync);

		// Assert
		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.ClearOnceAsync" />: a refused clear frees the gate and fails as it is.
	/// </summary>
	[Test]
	public async Task ClearOnceAsync_Frees_The_Gate_When_The_Clipboard_Is_Held()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		IClipboardGate gate = Substitute.For<IClipboardGate>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			builder.RegisterInstance(gate);
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		Task clearing = sut.ClearOnceAsync(clipboard.ContainsOwnershipMarkerAsync, clipboard.ClearAsync);

		// Assert
		await FluentActions.Awaiting(() => clearing)
			.Should()
			.ThrowAsync<ClipboardBusyException>();

		gate
			.Received(1)
			.Release();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.ClearOnceAsync" />: the clipboard is left alone once the condition no longer holds.
	/// </summary>
	[Test]
	public async Task ClearOnceAsync_Leaves_The_Clipboard_When_Not_Due()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose();

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		await sut.ClearOnceAsync(clipboard.ContainsOwnershipMarkerAsync, clipboard.ClearAsync);

		// Assert
		await clipboard
			.DidNotReceive()
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.RunAsync" />: a clear that fails for another reason than a held clipboard is not
	/// tried again and fails as it is.
	/// </summary>
	[Test]
	public async Task RunAsync_Lets_Another_Failure_Out_Without_A_Retry()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new InvalidOperationException()));

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		Task running = sut.RunAsync(
			ClearName,
			clipboard.ContainsOwnershipMarkerAsync,
			clipboard.ClearAsync,
			CancellationToken.None);

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = running.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await FluentActions.Awaiting(() => running)
			.Should()
			.ThrowAsync<InvalidOperationException>();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.RunAsync" />: the tries that meet a clipboard another program holds open write one
	/// debug line for the whole hold.
	/// </summary>
	[Test]
	public async Task RunAsync_Logs_A_Hold_Once_While_It_Lasts()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		ILogger logger = Substitute.For<ILogger>();

		FakeTimeProvider time = new();

		using CancellationTokenSource cancellation = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			logger
				.IsEnabled(LogEventLevel.Debug)
				.Returns(true);

			builder.RegisterInstance(logger);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		Task running = sut.RunAsync(
			ClearName,
			clipboard.ContainsOwnershipMarkerAsync,
			clipboard.ClearAsync,
			cancellation.Token);

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(cancellation.Cancel);

		await Task.Run(() => time.Advance(RetryDelay));

		await running.WithHangLimitAsync();

		// Assert
		logger
			.Received(1)
			.Debug(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.RunAsync" />: the tries end with the cancellation while the clipboard stays held.
	/// </summary>
	[Test]
	public async Task RunAsync_Stops_When_Cancelled()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		using CancellationTokenSource cancellation = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		Task running = sut.RunAsync(
			ClearName,
			clipboard.ContainsOwnershipMarkerAsync,
			clipboard.ClearAsync,
			cancellation.Token);

		// Act
		await Task.Run(cancellation.Cancel);

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		// The cancelled run ends on the thread pool.
		await running.WithHangLimitAsync();

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.RunAsync" />: the next try checks the condition again and leaves the clipboard alone
	/// once it no longer holds.
	/// </summary>
	[Test]
	public async Task RunAsync_Stops_When_No_Longer_Due()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// Due at the first try, something else copied by the second.
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(true, false);

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()));

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		Task running = sut.RunAsync(
			ClearName,
			clipboard.ContainsOwnershipMarkerAsync,
			clipboard.ClearAsync,
			CancellationToken.None);

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = running.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await running;

		await clipboard
			.Received(1)
			.ClearAsync();
	}

	/// <summary>
	/// <see cref="ClipboardClearRetry.RunAsync" />: a check or a clear that meets a clipboard another program holds open is
	/// tried again each second until the clipboard is free.
	/// </summary>
	[Test]
	public async Task RunAsync_Tries_Again_Each_Second_While_The_Clipboard_Is_Held()
	{
		// Arrange
		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// The check is held at the first try, the clear at the second, and both go through at the third.
			clipboard
				.ContainsOwnershipMarkerAsync()
				.Returns(
					Task.FromException<bool>(new ClipboardBusyException()),
					Task.FromResult(true),
					Task.FromResult(true));

			clipboard
				.ClearAsync()
				.Returns(Task.FromException(new ClipboardBusyException()), Task.CompletedTask);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<ClipboardGate>()
				.As<IClipboardGate>();
		});

		ClipboardClearRetry sut = mock.Create<ClipboardClearRetry>();

		// Act
		Task running = sut.RunAsync(
			ClearName,
			clipboard.ContainsOwnershipMarkerAsync,
			clipboard.ClearAsync,
			CancellationToken.None);

		await Task.Run(() => time.Advance(RetryDelay));

		await Task.Run(() => time.Advance(RetryDelay));

		// Assert
		bool isDone = running.IsCompleted;

		isDone
			.Should()
			.BeTrue();

		await running;

		await clipboard
			.Received(2)
			.ClearAsync();
	}
	#endregion
}
