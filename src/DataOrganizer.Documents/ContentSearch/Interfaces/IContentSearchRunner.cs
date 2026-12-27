using DataOrganizer.Documents.ContentSearch.Dto;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.ContentSearch.Interfaces;

/// <summary>
/// Runs one content search at a time in the background. Its members are called on the UI thread.
/// </summary>
public interface IContentSearchRunner
{
	#region Methods
	/// <summary>
	/// Asks the running search to end; its <c>report</c> is not called any more.
	/// </summary>
	void Cancel();

	/// <summary>
	/// Cancels the running search, waits for its end, saves the open editors and searches their stored contents;
	/// <paramref name="report" /> takes the results on the UI thread.
	/// </summary>
	Task RunAsync(ContentSearchRequest request, Action<ContentSearchReport> report);
	#endregion
}
