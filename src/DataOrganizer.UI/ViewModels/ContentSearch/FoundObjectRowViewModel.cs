using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Shared.Extensions;
using System.Linq;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row that heads the matches of an object.
/// </summary>
internal sealed class FoundObjectRowViewModel : ContentSearchRowViewModelBase
{
	#region Properties
	/// <summary>
	/// Names of the folders on the way to the object, as they were when it was found; empty at the root of the tree.
	/// </summary>
	public string FolderPath { get; }

	/// <summary>
	/// Number of matches in the object.
	/// </summary>
	public int MatchCount { get; }

	/// <inheritdoc />
	public override string Name => Item.Name;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the object and the number of its matches from <paramref name="result" />.
	/// </summary>
	public FoundObjectRowViewModel(ObjectSearchResult result) : base(result.Item)
	{
		FolderPath = result
			.Item
			.GetAllParents()
			.Reverse()
			.Select(static x => x.Name)
			.JoinAsString("/");

		MatchCount = result.Matches.Count;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Raises the change of <see cref="Name" /> after the object was renamed.
	/// </summary>
	public void NotifyNameChanged() => OnPropertyChanged(nameof(Name));
	#endregion
}
