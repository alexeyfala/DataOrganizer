using AwesomeAssertions;
using DataOrganizer.Documents.ContentSearch.Helpers;
using DataOrganizer.Shared.Helpers;

namespace DataOrganizer.Documents.UnitTests.ContentSearch.Helpers;

/// <summary>
/// Tests of <see cref="ContentSearchMessages" /> type.
/// </summary>
[TestFixture]
internal sealed class ContentSearchMessagesTests
{
	#region Methods
	/// <summary>
	/// <see cref="ContentSearchMessages.DatasetChanged" />: the message ends with the name of the dataset in quotes.
	/// </summary>
	[Test]
	public void DatasetChanged_Ends_With_The_Name_In_Quotes()
	{
		// Act
		string result = ContentSearchMessages.DatasetChanged("Name");

		// Assert
		result
			.Should()
			.EndWith($" {QuoteBuilder.Build("Name")}");
	}
	#endregion
}
