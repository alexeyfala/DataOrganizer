using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Documents.UnitTests.ContentSearch.TestHelpers.Factories;
using DataOrganizer.Documents.UnitTests.TextProcessing.TestHelpers.Factories;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.UI.ViewModels.ContentSearch;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.ViewModels.ContentSearch;

/// <summary>
/// Tests of <see cref="RecordMatchCommandsViewModel" /> type.
/// </summary>
[TestFixture]
internal sealed class RecordMatchCommandsViewModelTests
{
	#region Methods
	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: the key goes to the clipboard before the value, marked
	/// as sensitive when the dataset is decrypted.
	/// </summary>
	[TestCase(EncryptionStatus.None, false)]
	[TestCase(EncryptionStatus.Decrypted, true)]
	public async Task CopyKeyValueCommand_Copies_The_Key_And_The_Value(EncryptionStatus status, bool isSensitive)
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(clipboardWriter));

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		// Act
		await sut
			.CopyKeyValueCommand
			.ExecuteAsync(CreateRow(status));

		// Assert
		await clipboardWriter
			.Received(1)
			.WriteTextAsync("key    needle", isSensitive);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: a copy that ends after the window is closed does not
	/// fail.
	/// </summary>
	[Test]
	public async Task CopyKeyValueCommand_Does_Not_Fail_When_The_Copy_Ends_After_Dispose()
	{
		// Arrange
		TaskCompletionSource<bool> written = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(written.Task);

			builder.RegisterInstance(clipboardWriter);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		Task copy = sut
			.CopyKeyValueCommand
			.ExecuteAsync(CreateRow());

		sut.Dispose();

		// Act
		written.SetResult(true);

		// Assert
		Func<Task> act = () => copy;

		await act
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: the copied row is highlighted, and only when the
	/// clipboard took the text.
	/// </summary>
	[Test]
	public async Task CopyKeyValueCommand_Highlights_The_Row_Only_After_The_Write([Values] bool isWritten)
	{
		// Arrange
		KeyValueRowViewModel row = CreateRow();

		List<KeyValueRowViewModel> highlighted = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

			clipboardWriter
				.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>())
				.Returns(isWritten);

			builder.RegisterInstance(clipboardWriter);
		});

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		using IDisposable subscription = sut
			.HighlightSignal
			.Subscribe(highlighted.Add);

		// Act
		await sut
			.CopyKeyValueCommand
			.ExecuteAsync(row);

		// Assert
		highlighted
			.Should()
			.Equal(isWritten ? [row] : []);
	}

	/// <summary>
	/// <see cref="RecordMatchCommandsViewModel.CopyKeyValueCommand" />: a row whose value has been hidden is not copied, even
	/// when its menu had opened before.
	/// </summary>
	[Test]
	public async Task CopyKeyValueCommand_Leaves_Out_A_Hidden_Value()
	{
		// Arrange
		IClipboardTextWriter clipboardWriter = Substitute.For<IClipboardTextWriter>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(clipboardWriter));

		RecordMatchCommandsViewModel sut = mock.Create<RecordMatchCommandsViewModel>();

		KeyValueRowViewModel row = CreateRow();

		bool canCopyShown = sut
			.CopyKeyValueCommand
			.CanExecute(row);

		// Act
		row.HideValue();

		await sut
			.CopyKeyValueCommand
			.ExecuteAsync(row);

		// Assert
		canCopyShown
			.Should()
			.BeTrue();

		sut.CopyKeyValueCommand.CanExecute(row)
			.Should()
			.BeFalse();

		await clipboardWriter
			.DidNotReceive()
			.WriteTextAsync(Arg.Any<string>(), Arg.Any<bool>());
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates the row of a record with a shown value.
	/// </summary>
	private static KeyValueRowViewModel CreateRow(EncryptionStatus status = EncryptionStatus.None)
	{
		return new(
			ItemDtoFactory.CreateFileDto(encryptionStatus: status),
			SearchResultFactory.CreateRecordMatch(),
			TextQueryFactory.CreateTextQuery());
	}
	#endregion
}
