using CommunityToolkit.Mvvm.Messaging.Messages;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;

namespace DataOrganizer.UI.Messages.Documents;

/// <summary>
/// Request for the text selected in the text that a window shows; without a selection inside one line no one replies.
/// </summary>
internal sealed class SelectedTextMessage : RequestMessage<SelectedText>
{
	#region Properties
	/// <inheritdoc cref="SelectedTextSource" />
	public SelectedTextSource Source { get; }
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="SelectedTextMessage" /> class.
	/// </summary>
	public SelectedTextMessage(SelectedTextSource source) => Source = source;
	#endregion
}
