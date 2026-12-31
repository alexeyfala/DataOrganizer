using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.Editor.Extensions;

/// <summary>
/// Sends requests to the open editors.
/// </summary>
public static class MessengerExtensions
{
	#region Methods
	/// <summary>
	/// Asks every open editor to persist its pending changes and awaits all of them; <c>True</c> when all did.
	/// </summary>
	public static async Task<bool> FlushEditorsAsync(this IMessenger messenger)
	{
		FlushEditorsMessage request = new();

		messenger.Send(request);

		IReadOnlyCollection<bool> responses = await request
			.GetResponsesAsync()
			.ConfigureAwait(true);

		return responses.All(x => x);
	}

	/// <summary>
	/// Returns the records of a dataset as its editor shows them; <c>null</c> when it is not open or not loaded yet.
	/// </summary>
	public static IReadOnlyList<DatasetRecordBase>? RequestDatasetRecords(this IMessenger messenger, Guid fileId)
	{
		DatasetRecordsMessage request = messenger.Send(new DatasetRecordsMessage(fileId));

		return request.HasReceivedResponse
			? request.Response
			: null;
	}
	#endregion
}
