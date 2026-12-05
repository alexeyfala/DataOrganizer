using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Helpers;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Messages;
using DynamicData.Binding;
using SharpHook.Data;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.ViewModels.Dialogs;

/// <summary>
/// View model for <c>HotkeysEditorView</c>.
/// </summary>
public sealed partial class HotkeysEditorViewModel :
	ObservableDisposableBase,
	IRecipient<GlobalKeyReleasedMessage>
{
	#region Properties
	/// <summary>
	/// Maximum number of hotkeys.
	/// </summary>
	public static int MaxHotkeys { get; } = HotkeyLimits.MaxHotkeys;

	/// <summary>
	/// Buffer of keys for which the mask is used.
	/// </summary>
	public ObservableCollection<KeyStroke> Buffer { get; } = [];

	/// <summary>
	/// Text shown above the editor.
	/// </summary>
	[ObservableProperty]
	public partial string? Header { get; set; }

	/// <summary>
	/// <c>True</c> when the user has saved the hotkeys.
	/// </summary>
	public bool IsSaved { get; private set; }

	/// <summary>
	/// Hotkey list preview text.
	/// </summary>
	[ObservableProperty]
	public partial string Preview { get; set; } = Strings.AssigningHotkeys;
	#endregion

	#region Auto-Generated Commands
	/// <summary>
	/// Clears <see cref="Buffer" />.
	/// </summary>
	[RelayCommand]
	internal void Clear() => Buffer.Clear();

	/// <summary>
	/// Saves hotkeys and closes the view.
	/// </summary>
	[RelayCommand]
	internal void SaveAndClose()
	{
		IsSaved = true;

		_dialogHostCloser.Close();
	}
	#endregion

	#region Data
	/// <inheritdoc cref="IDialogHostCloser" />
	private readonly IDialogHostCloser _dialogHostCloser;

	/// <inheritdoc cref="IGlobalHookRunner" />
	private readonly IGlobalHookRunner _hookRunner;

	/// <summary>
	/// <c>True</c> when the <see cref="Buffer" /> should be cleared.
	/// </summary>
	private bool _isBufferCleared;
	#endregion

	#region Constructors
	/// <summary>
	/// Registers for messages, rebuilds the preview with each change of the keys and starts the global hook.
	/// </summary>
	public HotkeysEditorViewModel(
		IDialogHostCloser dialogHostCloser,
		IGlobalHookRunner hookRunner,
		IMessenger messenger,
		ITaskExceptionHandler exceptionHandler)
	{
		messenger.RegisterAll(this);

		Disposable
			.Create(() => messenger.UnregisterAll(this))
			.DisposeWith(_disposables);

		Buffer
			.ToObservableChangeSet()
			.Subscribe(_ => MakePreview())
			.DisposeWith(_disposables);

		_dialogHostCloser = dialogHostCloser;

		_hookRunner = hookRunner;

		exceptionHandler.Watch(hookRunner.StartAsync());
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Receive(GlobalKeyReleasedMessage message)
	{
		HandleKeyReleased(
			message.Mask,
			message.Code);
	}

	/// <summary>
	/// Stops the global hook and waits until it is actually stopped.
	/// </summary>
	public Task StopHookAsync(CancellationToken token = default) => _hookRunner.StopAsync(token);

	/// <summary>
	/// Handles a released key.
	/// </summary>
	internal void HandleKeyReleased(EventMask rawMask, KeyCode code)
	{
		EventMask mask = rawMask.ToModifiers();

		if (mask.IsDefault()
			|| code.IsModifierOrLock()
			|| (Buffer.Count != 0 && mask != Buffer.Last().Mask))
		{
			return;
		}

		if (!_isBufferCleared)
		{
			_isBufferCleared = true;

			Buffer.Clear();
		}

		if (Buffer.Count == MaxHotkeys)
		{
			return;
		}

		Buffer.Add(new()
		{
			Code = code,
			Mask = mask
		});
	}

	/// <summary>
	/// Controls creation value for <see cref="Preview" />.
	/// </summary>
	internal void MakePreview()
	{
		Preview = Buffer.Count > 0
			? Buffer.ToArray().GetHotkeysPresentation()
			: Strings.AssigningHotkeys;
	}

	/// <inheritdoc />
	protected override void AfterDispose()
	{
		base.AfterDispose();

		Buffer.Clear();
	}
	#endregion
}
