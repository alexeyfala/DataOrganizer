using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Notifications.Extensions;
using DataOrganizer.Infrastructure.Notifications.Helpers;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Workflows.HierarchyExchange.Helpers;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyExchange.Services;

/// <inheritdoc cref="IDataExporter" />
internal sealed class DataExporter : IDataExporter
{
	#region Data
	/// <summary>
	/// The exchange formats, in the order the file picker lists them.
	/// </summary>
	private readonly IExchangeFormat[] _formats;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="INotificationService" />
	private readonly INotificationService _notification;

	/// <inheritdoc cref="IFileSystemPicker" />
	private readonly IFileSystemPicker _picker;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DataExporter" /> class.
	/// </summary>
	public DataExporter(
		IEnumerable<IExchangeFormat> formats,
		IFileSystemPicker picker,
		ILogger logger,
		IMessenger messenger,
		INotificationService notification)
	{
		_formats = [.. formats];

		_logger = logger;

		_messenger = messenger;

		_notification = notification;

		_picker = picker;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public Task ExportDataAsync(IEnumerable<ExplorerItemDtoBase> hierarchy)
	{
		return ExportAsync(
			_formats,
			hierarchy.GetCount(),
			(format, filePath) => format.ExportAsync(filePath));
	}

	/// <inheritdoc />
	public Task ExportPartAsync(IEnumerable<ExplorerItemDtoBase> hierarchy, IReadOnlySet<Guid> ids)
	{
		return ExportAsync(
			[.. _formats.OfType<IPartialExportFormat>()],
			hierarchy.GetCount(ids),
			(format, filePath) => format.ExportPartAsync(filePath, ids));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Asks for a file of one of <paramref name="formats" />, showing the <paramref name="counts" /> of the exported objects,
	/// and writes it with <paramref name="export" />.
	/// </summary>
	private async Task ExportAsync<TFormat>(
		TFormat[] formats,
		HierarchyCounts counts,
		Func<TFormat, string, Task> export) where TFormat : class, IExchangeFormat
	{
		FileSaveParameters parameters = new()
		{
			DefaultExtension = KnownFileExtensions.Json.TrimStart('.'),
			FileTypes = [.. formats.Select(ExchangeFormats.CreateFileType)],
			ShowOverwritePrompt = true,
			SuggestedFileName = AppInfo.AppName,
			Title = $"{Strings.SaveAs} — {counts.AsString()}"
		};

		if (await _picker
			.SaveFileAsync(parameters)
			.ConfigureAwait(false) is not { } filePath)
		{
			return;
		}

		try
		{
			using ProgressScope _ = _messenger.ShowProgress();

			await export(ExchangeFormats.GetFormat(formats, filePath), filePath).ConfigureAwait(false);

			_notification.ShowInformationSnackbar(Strings.DataExportCompleted);
		}
		catch (Exception ex)
		{
			_logger.LogException(ex);

			_notification.ShowErrorSnackbar(Strings.FailedToExportData);
		}
	}
	#endregion
}
