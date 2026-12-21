using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using Serilog;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.GlobalHotkeys.Services;

/// <inheritdoc cref="IHotkeysEditingScenario" />
internal sealed class HotkeysEditingScenario : IHotkeysEditingScenario
{
	#region Data
	/// <inheritdoc cref="IFileHotkeyEditor" />
	private readonly IFileHotkeyEditor _fileHotkeyEditor;

	/// <inheritdoc cref="IHotkeysPrompt" />
	private readonly IHotkeysPrompt _hotkeysPrompt;

	/// <inheritdoc cref="IHotkeyTrackingControl" />
	private readonly IHotkeyTrackingControl _hotkeyTrackingControl;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="HotkeysEditingScenario" /> class.
	/// </summary>
	public HotkeysEditingScenario(
		IFileHotkeyEditor fileHotkeyEditor,
		IHotkeysPrompt hotkeysPrompt,
		IHotkeyTrackingControl hotkeyTrackingControl,
		ILogger logger)
	{
		_fileHotkeyEditor = fileHotkeyEditor;

		_hotkeysPrompt = hotkeysPrompt;

		_hotkeyTrackingControl = hotkeyTrackingControl;

		_logger = logger;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task EditAsync(FileDto file, IEnumerable<ExplorerItemDtoBase> hierarchy)
	{
		_logger.LogInformation("Show hotkeys editor");

		await _hotkeyTrackingControl
			.PauseHotkeyTrackingAsync()
			.ConfigureAwait(true);

		EditingHotkeysResult result = await _hotkeysPrompt
			.EditHotkeysAsync(file.Name, file.Hotkeys.ToKeyStrokes())
			.ConfigureAwait(true);

		if (result.IsSaved)
		{
			await _fileHotkeyEditor
				.OverwriteAsync(file, result.NewHotkeys, hierarchy)
				.ConfigureAwait(false);
		}

		_hotkeyTrackingControl.ResumeHotkeyTracking();
	}
	#endregion
}
