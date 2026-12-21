using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Extensions;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.Workflows.HierarchyExchange.Dto;
using DataOrganizer.Workflows.HierarchyExchange.Enums;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace DataOrganizer.Workflows.HierarchyExchange.Services;

/// <inheritdoc cref="IImportScenario" />
internal sealed class ImportScenario : IImportScenario
{
	#region Data
	/// <inheritdoc cref="IAutoLockControl" />
	private readonly IAutoLockControl _autoLockControl;

	/// <inheritdoc cref="IContentKeys" />
	private readonly IContentKeys _contentKeys;

	/// <inheritdoc cref="ICopyHistoryRecorder" />
	private readonly ICopyHistoryRecorder _copyHistoryRecorder;

	/// <inheritdoc cref="IDataExchangeService" />
	private readonly IDataExchangeService _dataExchange;

	/// <inheritdoc cref="IOpenFilesCloser" />
	private readonly IOpenFilesCloser _openFilesCloser;

	/// <inheritdoc cref="ISessionTreeState" />
	private readonly ISessionTreeState _sessionTreeState;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ImportScenario" /> class.
	/// </summary>
	public ImportScenario(
		IAutoLockControl autoLockControl,
		IContentKeys contentKeys,
		ICopyHistoryRecorder copyHistoryRecorder,
		IDataExchangeService dataExchange,
		IOpenFilesCloser openFilesCloser,
		ISessionTreeState sessionTreeState)
	{
		_autoLockControl = autoLockControl;

		_contentKeys = contentKeys;

		_copyHistoryRecorder = copyHistoryRecorder;

		_dataExchange = dataExchange;

		_openFilesCloser = openFilesCloser;

		_sessionTreeState = sessionTreeState;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<ImportDataResult?> ImportAsync(Collection<ExplorerItemDtoBase> hierarchy)
	{
		if (!await _openFilesCloser
			.TryCloseAsync([.. hierarchy.GetFilesBy(x => x.IsOpened())])
			.ConfigureAwait(true))
		{
			return null;
		}

		if (await _dataExchange
			.ImportDataAsync(hierarchy)
			.ConfigureAwait(true) is not { } result || result.Variant == ImportMode.None)
		{
			return null;
		}

		if (result.Variant == ImportMode.Replace)
		{
			hierarchy.Clear();

			_copyHistoryRecorder.Clear();

			_contentKeys.DiscardAllKeys();

			// The replaced objects took their shown contents with them.
			_autoLockControl.RefreshAutoLock();

			_sessionTreeState.Clear();
		}

		// Before the objects reach the tree, so that their rows show them as they were stored.
		_sessionTreeState.Remember(result.Imported);

		return result;
	}
	#endregion
}
