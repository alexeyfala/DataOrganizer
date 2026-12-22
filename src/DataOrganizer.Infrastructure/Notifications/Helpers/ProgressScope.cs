using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Infrastructure.Notifications.Messages;
using System;
using System.Threading;

namespace DataOrganizer.Infrastructure.Notifications.Helpers;

/// <summary>
/// Hides the progress bar of the editor when disposed, so the operation showing it cannot leave it on.
/// </summary>
public sealed class ProgressScope : IDisposable
{
	#region Data
	/// <inheritdoc cref="IMessenger" />
	private readonly IMessenger _messenger;

	/// <summary>
	/// <c>True</c> when the progress bar has already been hidden.
	/// </summary>
	private bool _isDisposed;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ProgressScope" /> class.
	/// </summary>
	internal ProgressScope(IMessenger messenger) => _messenger = messenger;
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		if (Interlocked.Exchange(ref _isDisposed, true))
		{
			return;
		}

		_messenger.Send(new ShowProgressBarMessage(false));
	}
	#endregion
}
