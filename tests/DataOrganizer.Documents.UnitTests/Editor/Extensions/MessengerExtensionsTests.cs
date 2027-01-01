using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.DatasetRecords.Models;
using DataOrganizer.Documents.Editor.Extensions;
using DataOrganizer.Documents.Editor.Messages;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.Documents.UnitTests.Editor.Extensions;

/// <summary>
/// Tests of <see cref="MessengerExtensions" /> type.
/// </summary>
[TestFixture]
internal sealed class MessengerExtensionsTests
{
	#region Methods
	/// <summary>
	/// <see cref="MessengerExtensions.FlushEditorsAsync" />: the flush fails when one of the editors could not save.
	/// </summary>
	[Test]
	public async Task FlushEditorsAsync_Returns_False_When_An_Editor_Did_Not_Save()
	{
		// Arrange
		// Holds its recipients strongly, so the recipients made here live through the test.
		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<FlushEditorsMessage>(new object(), static (_, message) => message.Reply(true));

		messenger.Register<FlushEditorsMessage>(new object(), static (_, message) => message.Reply(false));

		// Act
		bool result = await messenger.FlushEditorsAsync();

		// Assert
		result
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="MessengerExtensions.FlushEditorsAsync" />: the flush succeeds when every editor saved.
	/// </summary>
	[Test]
	public async Task FlushEditorsAsync_Returns_True_When_Every_Editor_Saved()
	{
		// Arrange
		// Holds its recipients strongly, so the recipients made here live through the test.
		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<FlushEditorsMessage>(new object(), static (_, message) => message.Reply(true));

		messenger.Register<FlushEditorsMessage>(new object(), static (_, message) => message.Reply(true));

		// Act
		bool result = await messenger.FlushEditorsAsync();

		// Assert
		result
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="MessengerExtensions.RequestDatasetRecords" />: a dataset that no editor shows gives no records.
	/// </summary>
	[Test]
	public void RequestDatasetRecords_Returns_Null_Without_An_Open_Editor()
	{
		// Arrange
		IMessenger messenger = new StrongReferenceMessenger();

		// Act
		IReadOnlyList<DatasetRecordBase>? records = messenger.RequestDatasetRecords(Guid.NewGuid());

		// Assert
		records
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="MessengerExtensions.RequestDatasetRecords" />: the open editor of the dataset gives its records.
	/// </summary>
	[Test]
	public void RequestDatasetRecords_Returns_The_Records_Of_The_Open_Editor()
	{
		// Arrange
		Guid fileId = Guid.NewGuid();

		DatasetRecordBase[] shown = [new ValueRecord()];

		// Holds its recipients strongly, so the recipient made here lives through the test.
		IMessenger messenger = new StrongReferenceMessenger();

		messenger.Register<DatasetRecordsMessage>(new object(), (_, message) =>
		{
			if (message.FileId == fileId)
			{
				message.Reply(shown);
			}
		});

		// Act
		IReadOnlyList<DatasetRecordBase>? records = messenger.RequestDatasetRecords(fileId);

		// Assert
		records
			.Should()
			.BeSameAs(shown);
	}
	#endregion
}
