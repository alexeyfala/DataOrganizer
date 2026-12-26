using CommunityToolkit.Mvvm.Messaging.Messages;

namespace DataOrganizer.UI.Messages.Documents;

/// <summary>
/// Request for the text selected in the file shown in the editor; without a selection inside one line no one replies.
/// </summary>
internal sealed class SelectedTextMessage : RequestMessage<string>;
