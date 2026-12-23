using Avalonia;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using DialogHostAvalonia;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Services.Dialogs;

/// <inheritdoc cref="IShownDialog" />
internal sealed class ShownDialog : IShownDialog
{
	#region Data
	/// <summary>
	/// Longest wait for the closing animation of the dialog.
	/// </summary>
	private static readonly TimeSpan HideTimeout = TimeSpan.FromSeconds(3.0);

	/// <summary>
	/// Popup of the host that shows the dialog.
	/// </summary>
	private readonly DialogOverlayPopupHost _host;

	/// <inheritdoc cref="IUiTimer" />
	private readonly IUiTimer _uiTimer;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ShownDialog" /> class.
	/// </summary>
	public ShownDialog(DialogOverlayPopupHost host, IUiTimer uiTimer)
	{
		_host = host;

		_uiTimer = uiTimer;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public async Task WaitUntilHiddenAsync()
	{
		TaskCompletionSource hidden = new();

		using IDisposable subscription = _host
			.GetObservable(DialogOverlayPopupHost.IsActuallyOpenProperty)
			.Subscribe(isOpen =>
			{
				if (!isOpen)
				{
					hidden.TrySetResult();
				}
			});

		// The animation runs on the render clock, so a stalled one must not hold the answer back.
		_uiTimer.Run(
			() =>
			{
				hidden.TrySetResult();

				return false;
			},
			HideTimeout);

		await hidden
			.Task
			.ConfigureAwait(true);
	}
	#endregion
}
