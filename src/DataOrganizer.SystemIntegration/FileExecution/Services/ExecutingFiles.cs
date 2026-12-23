using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Messages;
using Serilog;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Files the operating system runs for the work session: the only place that starts and closes them and marks them.
/// </summary>
internal sealed class ExecutingFiles :
	IExecutingFiles,
	IFileExecutor,
	IRecipient<CloseExecutingFileMessage>
{
	#region Properties
	/// <inheritdoc />
	public ReadOnlyObservableCollection<FileDto> Files { get; }
	#endregion

	#region Data
	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="ITaskExceptionHandler" />
	private readonly ITaskExceptionHandler _exceptionHandler;

	/// <inheritdoc cref="IExecutionEngine" />
	private readonly IExecutionEngine _executionEngine;

	/// <summary>
	/// Source of <see cref="Files" />.
	/// </summary>
	private readonly ObservableCollection<FileDto> _files = [];

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Creates an empty list of running files and registers it for its messages.
	/// </summary>
	public ExecutingFiles(
		IDispatcherAccessor dispatcher,
		IExecutionEngine executionEngine,
		ILogger logger,
		IMessenger messenger,
		ITaskExceptionHandler exceptionHandler)
	{
		_dispatcher = dispatcher;

		_executionEngine = executionEngine;

		_exceptionHandler = exceptionHandler;

		_logger = logger;

		Files = new(_files);

		messenger.RegisterAll(this);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Close(FileDto file)
	{
		_logger.LogInformation($"Closing an executed file in the operating system:{file.GetPropertyValues(
			true,
			nameof(FileDto.Id),
			nameof(FileDto.Name),
			nameof(FileDto.Kind))}");

		_dispatcher.Post(() =>
		{
			_files.Remove(file);

			file.IsExecuting = false;
		});

		_exceptionHandler.Watch(_executionEngine.CloseAsync(file.Id));
	}

	/// <inheritdoc />
	public Task CloseAllAsync() => _files
		.ToArray()
		.ForEachAsync(x => _executionEngine.CloseAsync(x.Id));

	/// <inheritdoc />
	public async Task<bool> ExecuteAsync(ExecuteFileParameters parameters)
	{
		if (!await _executionEngine
			.ExecuteAsync(parameters)
			.ConfigureAwait(true))
		{
			return false;
		}

		parameters.File.IsExecuting = true;

		_files.Add(parameters.File);

		return true;
	}

	/// <inheritdoc />
	public bool IsExecuting(Guid id) => _executionEngine.IsExecuting(id);

	/// <inheritdoc />
	public void Receive(CloseExecutingFileMessage message)
	{
		// The executing files change on the UI thread, so they are searched there.
		_dispatcher.Post(() =>
		{
			if (_files.FirstOrDefault(x => x.Id == message.FileId) is not { } file)
			{
				return;
			}

			Close(file);
		});
	}
	#endregion
}
