using Cysharp.Text;
using DataOrganizer.Documents.ContentSearch.Constants;
using DataOrganizer.Documents.ContentSearch.Enums;
using DataOrganizer.Shared.Properties;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace DataOrganizer.Documents.ContentSearch.Dto;

/// <summary>
/// Numbers of a content search.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Builds a status line from localized words")]
public sealed record ContentSearchTotals
{
	#region Properties
	/// <summary>
	/// Number of objects that stay encrypted.
	/// </summary>
	public required int Closed { get; init; }

	/// <summary>
	/// Number of matches shown.
	/// </summary>
	public required int Matches { get; init; }

	/// <summary>
	/// Number of objects shown with matches.
	/// </summary>
	public required int MatchingObjects { get; init; }

	/// <summary>
	/// Number of objects whose contents were searched.
	/// </summary>
	public required int Searched { get; init; }

	/// <inheritdoc cref="ContentSearchState" />
	public required ContentSearchState State { get; init; }

	/// <summary>
	/// Number of objects whose contents could not be read.
	/// </summary>
	public required int Unreadable { get; init; }
	#endregion

	#region Methods
	/// <summary>
	/// Creates the status line of the search; the objects left out show only when there are any.
	/// </summary>
	public string AsString()
	{
		using Utf16ValueStringBuilder builder = ZString.CreateStringBuilder();

		if (State == ContentSearchState.Cancelled)
		{
			builder.Append(Strings.SearchCancelled);

			builder.Append("  ");
		}
		else if (State == ContentSearchState.LimitReached)
		{
			string limit = ContentSearchLimits
				.MaxMatches
				.ToString("N0", CultureInfo.CurrentCulture);

			builder.Append(string.Format(
				CultureInfo.CurrentCulture,
				Strings.FirstMatchesShownFormat,
				limit));

			builder.Append("  ");
		}

		builder.Append($"{Strings.Matches}: {Matches}  {Strings.MatchingObjects}: {MatchingObjects}  {Strings.TotalObjectsSearched}: {Searched}");

		if (Closed > 0)
		{
			builder.Append($"  {Strings.EncryptedNotSearched}: {Closed}");
		}

		if (Unreadable > 0)
		{
			builder.Append($"  {Strings.NotRead}: {Unreadable}");
		}

		return builder.ToString();
	}
	#endregion
}
