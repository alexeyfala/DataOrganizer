using CommunityToolkit.Mvvm.ComponentModel;
using DataOrganizer.Documents.ContentSearch.Dto;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Shared.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace DataOrganizer.UI.ViewModels.ContentSearch;

/// <summary>
/// View model of the row that heads the matches of an object.
/// </summary>
internal sealed partial class FoundObjectRowViewModel : ContentSearchRowViewModelBase
{
	#region Properties
	/// <summary>
	/// Names of the folders on the way to the object, as they were when it was found; empty at the root of the tree.
	/// </summary>
	public string FolderPath { get; }

	/// <summary>
	/// <c>True</c> once the contents of the object were edited after the search.
	/// </summary>
	[ObservableProperty]
	public partial bool IsChangedAfterSearch { get; set; }

	/// <summary>
	/// <c>True</c> while <see cref="MatchRows" /> are in the list.
	/// </summary>
	[ObservableProperty]
	public partial bool IsExpanded { get; set; }

	/// <summary>
	/// Number of matches in the object.
	/// </summary>
	public int MatchCount { get; }

	/// <summary>
	/// Rows of the matches in the object, with those of the groups on the way to them.
	/// </summary>
	public IReadOnlyList<ContentSearchRowViewModelBase> MatchRows { get; }

	/// <inheritdoc />
	public override string Name => Item.Name;
	#endregion

	#region Constructors
	/// <summary>
	/// Takes the object and its matches of <paramref name="query" /> from <paramref name="result" />.
	/// </summary>
	public FoundObjectRowViewModel(ObjectSearchResult result, TextQuery query) : base(result.Item)
	{
		FolderPath = result
			.Item
			.GetAllParents()
			.Reverse()
			.Select(static x => x.Name)
			.JoinAsString("/");

		MatchCount = result
			.Matches
			.Count;

		MatchRows =
		[
			.. MatchRowBuilder.Build(
				result.Item,
				result.Matches,
				query)
		];
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public override EditorTargetBase? CreateTarget(TextQuery query) => null;

	/// <summary>
	/// Raises the change of <see cref="Name" /> after the object was renamed.
	/// </summary>
	public void NotifyNameChanged() => OnPropertyChanged(nameof(Name));
	#endregion
}
