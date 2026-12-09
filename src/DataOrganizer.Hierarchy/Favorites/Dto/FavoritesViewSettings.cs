using System;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace DataOrganizer.Hierarchy.Favorites.Dto;

/// <summary>
/// The settings for "Favorites" view.
/// </summary>
public sealed class FavoritesViewSettings
{
	#region Properties
	/// <summary>
	/// A sequence of <see cref="FavoriteCategory" />.
	/// </summary>
	[JsonIgnore]
	public Collection<FavoriteCategory> Categories { get; } = [];

	/// <summary>
	/// Navigation column width.
	/// </summary>
	public double NavigationColumnWidth { get; set; }

	/// <summary>
	/// Ordered identifiers of categories.
	/// </summary>
	public Collection<Guid> OrderedCategoryIds { get; init; } = [];

	/// <summary>
	/// Selected category identifier.
	/// </summary>
	public Guid SelectedCategoryId { get; set; }

	/// <summary>
	/// A sequence of <see cref="FavoriteSelection" />.
	/// </summary>
	public Collection<FavoriteSelection> SelectedPairs { get; init; } = [];
	#endregion
}
