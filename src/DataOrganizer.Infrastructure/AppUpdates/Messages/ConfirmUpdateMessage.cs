using CommunityToolkit.Mvvm.Messaging.Messages;

namespace DataOrganizer.Infrastructure.AppUpdates.Messages;

/// <summary>
/// Request asking the main window whether to open the page of a newer application version.
/// </summary>
public sealed class ConfirmUpdateMessage : AsyncRequestMessage<bool>
{
	#region Properties
	/// <summary>
	/// The text of the question.
	/// </summary>
	public string Text { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ConfirmUpdateMessage" /> class.
	/// </summary>
	internal ConfirmUpdateMessage(string text)
	{
		Text = text;
	}
	#endregion
}
