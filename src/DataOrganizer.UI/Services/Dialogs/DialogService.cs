using Avalonia.Controls;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Entities.Enums;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Enums;
using DataOrganizer.Infrastructure.DialogContracts.Helpers;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Messages;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Security.Enums;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.Views.Dialogs;
using DataOrganizer.UI.Views.Settings;
using DataOrganizer.Workflows.HierarchyExchange.Enums;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using DialogHostAvalonia;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Services.Dialogs;

/// <summary>
/// Shows the dialogs and the prompts of the application in the dialog hosts of its windows.
/// </summary>
internal sealed class DialogService :
	IAppPickerPrompt,
	IConfirmationPrompt,
	IDialogService,
	IHotkeysPrompt,
	IImportModePrompt,
	IPasswordPrompt,
	ITextInputPrompt
{
	#region Data
	/// <inheritdoc cref="IDialogCloser" />
	private readonly IDialogCloser _dialogCloser;

	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <inheritdoc cref="ISettingsCloseGuard" />
	private readonly ISettingsCloseGuard _settingsCloseGuard;

	/// <inheritdoc cref="IViewFactory" />
	private readonly IViewFactory _viewFactory;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="DialogService" /> class.
	/// </summary>
	public DialogService(
		IDialogCloser dialogCloser,
		IDispatcherAccessor dispatcher,
		ILogger logger,
		IMessenger messenger,
		ISettingsCloseGuard settingsCloseGuard,
		IViewFactory viewFactory)
	{
		_dialogCloser = dialogCloser;

		_dispatcher = dispatcher;

		_logger = logger;

		_messenger = messenger;

		_settingsCloseGuard = settingsCloseGuard;

		_viewFactory = viewFactory;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task<EditingHotkeysResult> EditHotkeysAsync(string name, IEnumerable<KeyStroke> initialHotkeys)
	{
		HotkeysEditorViewModel viewModel = _viewFactory.CreateViewModel<HotkeysEditorViewModel>();

		viewModel.Header = ObjectHeaderBuilder.Build(Strings.Hotkeys, name);

		viewModel
			.Buffer
			.AddRange(initialHotkeys);

		await ShowDialogAsync<HotkeysEditorView>(viewModel).ConfigureAwait(false);

		// The native hook is process-wide, it must be fully down before the next one starts.
		await viewModel
			.StopHookAsync()
			.ConfigureAwait(false);

		try
		{
			return new(viewModel.IsSaved, [.. viewModel.Buffer]);
		}
		finally
		{
			viewModel.Dispose();
		}
	}

	/// <inheritdoc />
	public async Task<AssociatedAppInfo?> PickAppAsync(IEnumerable<AssociatedAppInfo> candidates, bool isSensitive)
	{
		AppPickerViewModel viewModel = _viewFactory.CreateViewModel<AppPickerViewModel>();

		viewModel.Header = Strings.OpenWith;

		viewModel.IsSensitive = isSensitive;

		viewModel
			.Candidates
			.AddRange(candidates);

		Task dialogClosed = ShowDialogAsync<AppPickerView>(viewModel);

		return await viewModel
			.GetResultAsync(dialogClosed)
			.ConfigureAwait(false);
	}

	/// <inheritdoc />
	public async Task<KeyValueInput?> RequestKeyValueInputAsync(KeyValueInputParameters parameters)
	{
		KeyValueInputViewModel viewModel = _viewFactory.CreateViewModel<KeyValueInputViewModel>();

		viewModel.Initialize(parameters);

		viewModel.DialogHostIdentifier = parameters.DialogHostIdentifier;

		Task dialogClosed = ShowDialogAsync<KeyValueInputView>(viewModel, parameters.DialogHostIdentifier);

		if (!await viewModel
			.GetResultAsync(dialogClosed)
			.ConfigureAwait(false) || viewModel.Key is not { } key)
		{
			return null;
		}

		return new()
		{
			IsSecondaryConfirmed = viewModel.IsSecondaryConfirmed,
			Key = key,
			Value = viewModel.Value
		};
	}

	/// <inheritdoc />
	public async Task<TextInputResult> RequestMultilineTextAsync(
		string? text,
		string? name = null,
		bool isSensitive = false)
	{
		MultilineTextEditViewModel viewModel = _viewFactory.CreateViewModel<MultilineTextEditViewModel>();

		viewModel.Header = NoteHeaderBuilder.Build(name);

		viewModel.IsSensitive = isSensitive;

		viewModel.Text = text;

		Task dialogClosed = ShowDialogAsync<MultilineTextEditView>(viewModel);

		if (!await viewModel
			.GetResultAsync(dialogClosed)
			.ConfigureAwait(false))
		{
			return new();
		}

		return new(IsConfirmed: true, Value: viewModel.Text);
	}

	/// <inheritdoc />
	public Task<PinnedSecret> RequestPasswordAsync(
		string header,
		string? label = null,
		string? description = null,
		PasswordPromptMode mode = PasswordPromptMode.Verify)
	{
		_logger.LogInformation("Show password box");

		return _dispatcher.PostAsync(async () =>
		{
			try
			{
				PasswordBoxViewModel viewModel = _viewFactory.CreateViewModel<PasswordBoxViewModel>();

				viewModel.Header = header;

				viewModel.Label = label ?? Strings.Password;

				viewModel.Description = description;

				viewModel.IsConfirmationVisible = mode == PasswordPromptMode.Create;

				PasswordBoxView view = _viewFactory.CreateUserControl<PasswordBoxView>(viewModel);

				Task dialogClosed = ShowInHostAsync(view, DialogHostIdentifiers.Main);

				bool confirmed = await viewModel
					.GetResultAsync(dialogClosed)
					.ConfigureAwait(true);

				return CapturePasswordAndScrub(
					view.PasswordInput,
					confirmed,
					view.ConfirmationInput);
			}
			catch (Exception ex)
			{
				_logger.LogException(ex);

				throw;
			}
		});
	}

	/// <inheritdoc />
	public Task<bool> RequestYesCancelAsync(string text)
	{
		return RequestYesAsync(
			text,
			YesNoCancelButtons.YesCancel,
			DialogHostIdentifiers.Main,
			isSensitive: false);
	}

	/// <inheritdoc />
	public Task<bool> RequestYesNoAsync(
		string text,
		string dialogHostIdentifier = DialogHostIdentifiers.Main,
		bool isSensitive = false)
	{
		return RequestYesAsync(
			text,
			YesNoCancelButtons.YesNo,
			dialogHostIdentifier,
			isSensitive);
	}

	/// <inheritdoc />
	public Task<ImportMode> SelectImportModeAsync()
	{
		ImportListSelectorViewModel viewModel = _viewFactory.CreateViewModel<ImportListSelectorViewModel>();

		viewModel.Header = Strings.ImportList;

		Task dialogClosed = ShowDialogAsync<ImportListSelectorView>(viewModel);

		return viewModel.GetResultAsync(dialogClosed);
	}

	/// <inheritdoc />
	public async Task<EntityCreationResult?> ShowEntityCreationAsync(string? folderName)
	{
		EntityCreationViewModel viewModel = _viewFactory.CreateViewModel<EntityCreationViewModel>();

		viewModel.Header = folderName is null
			? Strings.AddToMainList
			: ObjectHeaderBuilder.Build(Strings.AddToFolder, folderName);

		Task dialogClosed = ShowDialogAsync<EntityCreationView>(viewModel);

		try
		{
			if (!await viewModel
				.GetResultAsync(dialogClosed)
				.ConfigureAwait(false))
			{
				return null;
			}

			EntityKind kind = viewModel switch
			{
				{ IsFolderSelected: true } => EntityKind.Folder,
				{ IsFileSelected: true } => EntityKind.File,
				{ IsDatasetSelected: true } => EntityKind.Dataset,
				_ => throw new UnreachableException()
			};

			return new(viewModel.Name, kind);
		}
		finally
		{
			viewModel.SaveSettingsToFile();
		}
	}

	/// <inheritdoc />
	public Task ShowPropertiesAsync(string name, IEnumerable<PropertyDescription> properties)
	{
		PropertiesViewModel viewModel = _viewFactory.CreateViewModel<PropertiesViewModel>();

		viewModel.Header = ObjectHeaderBuilder.Build(Strings.Properties, name);

		viewModel
			.Properties
			.AddRange(properties);

		return ShowDialogAsync<PropertiesView>(viewModel);
	}

	/// <inheritdoc />
	public async Task ShowSettingsAsync()
	{
		SettingsViewModel viewModel = _viewFactory.CreateViewModel<SettingsViewModel>();

		await ShowInHostAsync(
			_viewFactory.CreateUserControl<SettingsView>(viewModel),
			DialogHostIdentifiers.Main,
			ClosingSettings).ConfigureAwait(false);

		// Turns closing with unsaved changes (Escape, the close button, a click away) into
		// an in-place confirmation instead of a silent discard.
		void ClosingSettings(object sender, DialogClosingEventArgs args)
		{
			if (!_settingsCloseGuard.ShouldConfirmClose)
			{
				return;
			}

			args.Cancel();

			viewModel.IsConfirmingClose = true;
		}
	}

	/// <summary>
	/// Captures the password into a pinned buffer when confirmed with non-blank input,
	/// then scrubs and clears both source <see cref="TextBox" /> instances on every path.
	/// </summary>
	/// <returns>
	/// The captured secret, empty when not confirmed or blank; the caller owns it.
	/// </returns>
	internal static PinnedSecret CapturePasswordAndScrub(
		TextBox input,
		bool confirmed,
		TextBox? confirmation = null)
	{
		try
		{
			if (confirmed && !string.IsNullOrWhiteSpace(input.Text))
			{
				return StringWiper.CaptureAndWipe(input.Text);
			}

			return new(length: 0);
		}
		finally
		{
			Scrub(input);

			if (confirmation is not null)
			{
				Scrub(confirmation);
			}
		}

		static void Scrub(TextBox target)
		{
			if (!string.IsNullOrEmpty(target.Text))
			{
				StringWiper.Wipe(target.Text);
			}

			target.Text = null;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Asks a question with the buttons in a dialog host; <c>True</c> when the answer is
	/// <see cref="YesNoCancelAnswer.Yes" />.
	/// </summary>
	private async Task<bool> RequestYesAsync(
		string text,
		YesNoCancelButtons buttons,
		string dialogHostIdentifier,
		bool isSensitive)
	{
		YesNoCancelBoxViewModel viewModel = _viewFactory.CreateViewModel<YesNoCancelBoxViewModel>();

		viewModel.IsSensitive = isSensitive;

		viewModel.Text = text;

		viewModel.DialogHostIdentifier = dialogHostIdentifier;

		Task dialogClosed = ShowDialogAsync<YesNoCancelBoxView>(viewModel, dialogHostIdentifier);

		YesNoCancelAnswer result = await viewModel
			.GetResultAsync(dialogClosed, buttons)
			.ConfigureAwait(false);

		return result == YesNoCancelAnswer.Yes;
	}

	/// <summary>
	/// Shows the view of a view model in a dialog host; the task ends with the result of the dialog when it closes.
	/// </summary>
	private Task<object?> ShowDialogAsync<TView>(object viewModel, string dialogHostIdentifier = DialogHostIdentifiers.Main) where TView : UserControl
	{
		return ShowInHostAsync(_viewFactory.CreateUserControl<TView>(viewModel), dialogHostIdentifier);
	}

	/// <summary>
	/// Shows a view in a dialog host; the task ends with the result of the dialog when it closes, and at once while the host
	/// shows another dialog, which the callers take for a cancel.
	/// </summary>
	private Task<object?> ShowInHostAsync(
		UserControl view,
		string dialogHostIdentifier,
		DialogClosingEventHandler? closingHandler = null)
	{
		// A host takes one dialog at a time, and the open one waits for its answer.
		if (_dialogCloser.FindShownDialog(dialogHostIdentifier) is not null)
		{
			_logger.LogInformation($@"The dialog host ""{dialogHostIdentifier}"" shows a dialog already, the request is cancelled");

			return Task.FromResult<object?>(null);
		}

		if (dialogHostIdentifier == DialogHostIdentifiers.Main)
		{
			_messenger.Send(new DialogRequestedMessage());
		}

		return DialogHost.Show(
			view,
			dialogHostIdentifier,
			openedEventHandler: null,
			closingHandler);
	}
	#endregion
}
