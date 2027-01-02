using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Reactive.Concurrency;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Infrastructure.Diagnostics.Services;

/// <inheritdoc cref="IGlobalExceptionHandler" />
internal sealed class GlobalExceptionHandler : IDisposable, IGlobalExceptionHandler
{
	#region Data
	/// <inheritdoc cref="CompositeDisposable" />
	private readonly CompositeDisposable _disposables = [];

	/// <summary>
	/// Set of previously handled exceptions.
	/// </summary>
	private readonly HashSet<string> _handledExceptions = [];

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="Lock" />
	private readonly Lock _mutex = new();

	/// <inheritdoc cref="IPlatform" />
	private readonly IPlatform _platform;

	/// <summary>
	/// <c>True</c> when the service has already been disposed.
	/// </summary>
	private bool _isDisposed;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="GlobalExceptionHandler" /> class.
	/// </summary>
	public GlobalExceptionHandler(ILogger logger, IPlatform platform)
	{
		_logger = logger;

		_platform = platform;
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// Handles <see cref="AppDomain.UnhandledException" />.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Raising the event would end the test process")]
	private void CurrentDomain_UnhandledException(UnhandledExceptionEventArgs e)
	{
		HandleException((Exception)e.ExceptionObject);
	}

	/// <summary>
	/// Handles <see cref="TaskScheduler.UnobservedTaskException" />.
	/// </summary>
	private void TaskScheduler_UnobservedTaskException(UnobservedTaskExceptionEventArgs e)
	{
		// Stryker disable once Statement : the flag changes nothing without the policy that ends the process
		e.SetObserved();

		if (_platform.IsLinux && IsBenignDBusAccentColorFailure(e.Exception))
		{
			// Known Avalonia bug: DBusPlatformSettings reads the FreeDesktop appearance portal's accent color as a struct,
			// but some portals return another variant type, so the fire-and-forget read faults. Theming is unaffected.
			_logger.LogDebug($"Suppressed unobserved DBus accent-color failure: {e.Exception.GetBaseException().Message}");

			return;
		}

		HandleException(e.Exception);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		// Stryker disable once Block,Statement : a second pass disposes and clears what is gone already
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		_disposables.Dispose();

		// Stryker disable once Statement : the set goes with the handler, which hears nothing any more
		_handledExceptions.Clear();
	}

	/// <inheritdoc />
	public void StartMonitoring()
	{
		// By default a subscription ended on another thread only posts its end to the context of the subscriber.
		IScheduler scheduler = Scheduler.Immediate;

		Observable
			.FromEventPattern<UnhandledExceptionEventHandler, UnhandledExceptionEventArgs>(
				// Stryker disable once Assignment : raising the event would end the test process
				static x => AppDomain.CurrentDomain.UnhandledException += x,
				// Stryker disable once Assignment : raising the event would end the test process
				static x => AppDomain.CurrentDomain.UnhandledException -= x,
				scheduler)
			.Subscribe(x => CurrentDomain_UnhandledException(x.EventArgs))
			.DisposeWith(_disposables);

		Observable
			.FromEventPattern<UnobservedTaskExceptionEventArgs>(
				static x => TaskScheduler.UnobservedTaskException += x,
				static x => TaskScheduler.UnobservedTaskException -= x,
				scheduler)
			.Subscribe(x => TaskScheduler_UnobservedTaskException(x.EventArgs))
			.DisposeWith(_disposables);
	}

	/// <summary>
	/// <c>True</c> when the aggregated exception has leaves and every one of them satisfies <paramref name="predicate" />.
	/// </summary>
	internal static bool AreAllLeaves(AggregateException aggregate, Func<Exception, bool> predicate)
	{
		ReadOnlyCollection<Exception> leafExceptions = aggregate
			.Flatten()
			.InnerExceptions;

		if (leafExceptions.Count == 0)
		{
			return false;
		}

		foreach (Exception leaf in leafExceptions)
		{
			if (!predicate(leaf))
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>
	/// <c>True</c> for a failure of any type inside Avalonia's reader of the FreeDesktop settings portal.
	/// </summary>
	internal static bool IsPlatformSettingsFailure(string? stackTrace)
	{
		const string platformSettingsTypeName = "Avalonia.FreeDesktop.DBusPlatformSettings";

		return stackTrace?.Contains(platformSettingsTypeName, StringComparison.Ordinal) == true;
	}

	/// <summary>
	/// Handles the exception.
	/// </summary>
	internal void HandleException(Exception exception)
	{
		lock (_mutex)
		{
			if (!_handledExceptions.Add($"{exception.GetType().Name}: {exception.Message}"))
			{
				return;
			}

			_logger.LogException("Unhandled Exception", exception);

			if (_handledExceptions.Count < 5)
			{
				return;
			}

			_handledExceptions.Clear();
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// <c>True</c> when the aggregated exception is exclusively composed of Avalonia's accent-color
	/// read failures from the FreeDesktop appearance portal on Linux.
	/// </summary>
	private static bool IsBenignDBusAccentColorFailure(AggregateException aggregate)
	{
		return AreAllLeaves(aggregate, x => IsPlatformSettingsFailure(x.StackTrace));
	}
	#endregion
}
