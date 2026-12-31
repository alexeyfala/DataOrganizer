using AwesomeAssertions;
using DataOrganizer.Documents.TextProcessing.Dto;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Security.Helpers;
using DataOrganizer.UI.ViewModels.ContentSearch;
using System.Collections.Generic;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="RecordRowViewModelBase" /> type.
/// </summary>
[TestFixture]
internal sealed class RecordRowViewModelBaseTests
{
	#region Methods
	/// <summary>
	/// <see cref="RecordRowViewModelBase.HideValue" />: the value leaves the row and its name, and the row tells of it.
	/// </summary>
	[Test]
	public void HideValue_Takes_The_Value_Out_Of_The_Row([Values] bool hasKey)
	{
		// Arrange
		RecordRowViewModelBase sut = CreateRow(hasKey, "needle");

		List<string?> changes = [];

		sut.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

		// Act
		sut.HideValue();

		// Assert
		sut.Value
			.Should()
			.BeNull();

		sut.IsHidden
			.Should()
			.BeTrue();

		sut.Name
			.Should()
			.NotContain("needle");

		changes
			.Should()
			.Contain([nameof(sut.Value), nameof(sut.IsHidden), nameof(sut.Name), nameof(sut.ValueQuery)]);
	}

	/// <summary>
	/// <see cref="RecordRowViewModelBase.IsSecret" />: a value found hidden or hidden later can be opened in the row, also after
	/// it was opened.
	/// </summary>
	[Test]
	public void IsSecret_Stays_Once_The_Value_Was_Hidden([Values] bool isFoundHidden)
	{
		// Arrange
		RecordRowViewModelBase sut = CreateRow(hasKey: true, isFoundHidden ? null : "needle");

		bool wasSecret = sut.IsSecret;

		// Act
		sut.HideValue();

		sut.ShowValue("needle");

		// Assert
		wasSecret
			.Should()
			.Be(isFoundHidden);

		sut.IsSecret
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ContentSearchRowViewModelBase.Name" />: the row is named by what it shows, a hidden value by words and not by
	/// its mask.
	/// </summary>
	[Test]
	public void Name_Tells_What_The_Row_Shows([Values] bool isHidden)
	{
		// Act
		RecordRowViewModelBase record = CreateRow(hasKey: true, isHidden ? null : "needle");

		RecordRowViewModelBase value = CreateRow(hasKey: false, isHidden ? null : "needle");

		// Assert
		record.Name
			.Should()
			.Be($"key {value.Name}");

		value.Name
			.Should()
			.NotBeEmpty();

		value.Name
			.Should()
			.NotContain(SecretMask.Text);
	}

	/// <summary>
	/// <see cref="RecordRowViewModelBase.ShowValue" />: the opened value is in the row and in its name, and the query of the
	/// search is highlighted in it.
	/// </summary>
	[Test]
	public void ShowValue_Puts_The_Value_Into_The_Row([Values] bool hasKey)
	{
		// Arrange
		RecordRowViewModelBase sut = CreateRow(hasKey, value: null);

		// Act
		sut.ShowValue("needle");

		// Assert
		sut.Value
			.Should()
			.Be("needle");

		sut.IsHidden
			.Should()
			.BeFalse();

		sut.Name
			.Should()
			.EndWith("needle");

		sut.ValueQuery
			.Should()
			.Be(sut.Query);
	}

	/// <summary>
	/// <see cref="RecordRowViewModelBase.ValueQuery" />: an open value takes the query of the search, a hidden one the whole
	/// mask, and only when it matches.
	/// </summary>
	[Test]
	public void ValueQuery_Of_A_Hidden_Value_Matches_The_Mask([Values] bool isValueMatch)
	{
		// Arrange
		TextQuery query = TextQueryFactory.CreateTextQuery();

		KeyValueRowViewModel sut = new(
			ItemDtoFactory.CreateFileDto(),
			SearchResultFactory.CreateRecordMatch(isValueMatch: isValueMatch),
			query);

		TextQuery? openQuery = sut.ValueQuery;

		// Act
		sut.HideValue();

		// Assert
		openQuery
			.Should()
			.Be(query);

		sut.ValueQuery
			.Should()
			.Be(isValueMatch ? TextQueryFactory.CreateTextQuery(SecretMask.Text) : null);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the row of a record with a key or of a value alone; no value stands for a hidden one.
	/// </summary>
	private static RecordRowViewModelBase CreateRow(bool hasKey, string? value)
	{
		return hasKey
			? new KeyValueRowViewModel(
				ItemDtoFactory.CreateFileDto(),
				SearchResultFactory.CreateRecordMatch(value: value),
				TextQueryFactory.CreateTextQuery())
			: new ValueRowViewModel(
				ItemDtoFactory.CreateFileDto(),
				SearchResultFactory.CreateRecordMatch(key: null, value),
				TextQueryFactory.CreateTextQuery());
	}
	#endregion
}
