using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.UI.Dto;
using DataOrganizer.UI.Enums;
using DataOrganizer.UI.Messages.Documents;

namespace DataOrganizer.UI.Extensions;

/// <summary>
/// Sends the requests of the view models to the shown texts.
/// </summary>
internal static class MessengerExtensions
{
	#region Methods
	/// <summary>
	/// Returns the text selected inside one line in the window <paramref name="source" />; <c>null</c> without such a
	/// selection.
	/// </summary>
	public static SelectedText? RequestSelectedText(this IMessenger messenger, SelectedTextSource source)
	{
		SelectedTextMessage request = messenger.Send(new SelectedTextMessage(source));

		return request.HasReceivedResponse
			? request.Response
			: null;
	}
	#endregion
}
