using AwesomeAssertions;
using DataOrganizer.Hierarchy.Favorites.Dto;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Services;
using System.Text.Json;

namespace DataOrganizer.Hierarchy.UnitTests.Favorites.Dto;

/// <summary>
/// Guards that the favorites settings left by an earlier build still open.
/// </summary>
[TestFixture]
internal sealed class FavoritesViewSettingsFormatCompatibilityTests
{
	#region Data
	/// <summary>
	/// Settings of the favorites as an earlier build wrote them.
	/// </summary>
	private const string RecordedSettings = """
		{
		  "NavigationColumnWidth": 242,
		  "OrderedCategoryIds": [
		    "21805893-0ea6-4429-a465-b6a382d45162",
		    "854ac21e-1577-464e-8406-04371695eae8",
		    "0016d25f-b363-40a0-8284-0dcf085b1603",
		    "8449888f-d635-4c9c-8ab0-b1cf2f8724da"
		  ],
		  "SelectedCategoryId": "21805893-0ea6-4429-a465-b6a382d45162",
		  "SelectedPairs": [
		    {
		      "CategoryId": "8449888f-d635-4c9c-8ab0-b1cf2f8724da",
		      "FavoriteId": "89385883-64dd-486b-a08f-45cef8fc6b4a"
		    }
		  ]
		}
		""";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SystemTextJsonSerializer.Deserialize{T}(string,JsonSerializerOptions)" />: the settings of the
	/// favorites that an earlier build wrote are read whole, the categories in their order.
	/// </summary>
	[Test]
	public void Deserialize_Reads_The_Settings_Of_An_Earlier_Build()
	{
		// Arrange
		SystemTextJsonSerializer sut = new();

		// Act
		FavoritesViewSettings? result = sut.Deserialize<FavoritesViewSettings>(
			RecordedSettings,
			JsonDefaults.StrictReadOptions);

		// Assert
		result
			.Should()
			.BeEquivalentTo(
				new FavoritesViewSettings
				{
					NavigationColumnWidth = 242,
					OrderedCategoryIds =
					[
						new("21805893-0ea6-4429-a465-b6a382d45162"),
						new("854ac21e-1577-464e-8406-04371695eae8"),
						new("0016d25f-b363-40a0-8284-0dcf085b1603"),
						new("8449888f-d635-4c9c-8ab0-b1cf2f8724da")
					],
					SelectedCategoryId = new("21805893-0ea6-4429-a465-b6a382d45162"),
					SelectedPairs =
					[
						new()
						{
							CategoryId = new("8449888f-d635-4c9c-8ab0-b1cf2f8724da"),
							FavoriteId = new("89385883-64dd-486b-a08f-45cef8fc6b4a")
						}
					]
				},
				static x => x.WithStrictOrdering());
	}
	#endregion
}
