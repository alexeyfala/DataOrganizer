using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Properties;

namespace DataOrganizer.Documents.ContentSearch.Helpers;

/// <summary>
/// Composes the messages about the results of the content search.
/// </summary>
internal static class ContentSearchMessages
{
	#region Methods
	/// <summary>
	/// Message that the place of a hidden value of the named dataset may hold another one.
	/// </summary>
	public static string DatasetChanged(string? datasetName) => $"{Strings.DatasetChangedAfterSearch}: {QuoteBuilder.Build(datasetName)}";
	#endregion
}
