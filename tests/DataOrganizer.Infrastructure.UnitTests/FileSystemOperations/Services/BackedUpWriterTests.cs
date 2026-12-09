using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Database.Repository.Services.Database;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.FileSystemOperations.Services;
using DataOrganizer.Infrastructure.Notifications.Interfaces;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.TestSupport.Database;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;
using Testably.Abstractions.Testing;

namespace DataOrganizer.Infrastructure.UnitTests.FileSystemOperations.Services;

/// <summary>
/// Tests of <see cref="BackedUpWriter" /> type.
/// </summary>
[TestFixture]
internal sealed class BackedUpWriterTests
{
	#region Methods
	/// <summary>
	/// <see cref="BackedUpWriter.WriteAsync" />: the copy made for the write is erased once the write is over.
	/// </summary>
	[Test]
	public async Task WriteAsync_Erases_The_Copy_After_The_Write()
	{
		// Arrange
		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		MockFileSystem files = new();

		using DatabaseBackup backup = DatabaseFactory.CreateDatabaseBackup(fileEraser, files);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbBackupService backupService = Substitute.For<IDbBackupService>();

			backupService
				.CreateBackupAsync(Arg.Any<CancellationToken>())
				.Returns(backup);

			files
				.File
				.WriteAllBytes(backup.FilePath, [1]);

			builder.RegisterInstance(backupService);
		});

		BackedUpWriter sut = mock.Create<BackedUpWriter>();

		// Act
		await sut.WriteAsync(() => Task.FromResult(true));

		// Assert
		fileEraser
			.Received(1)
			.EraseAndDeleteFile(backup.FilePath);
	}

	/// <summary>
	/// <see cref="BackedUpWriter.WriteAsync" />: a done write keeps the database as it wrote it.
	/// </summary>
	[Test]
	public async Task WriteAsync_Keeps_A_Done_Write()
	{
		// Arrange
		IDbBackupService backupService = Substitute.For<IDbBackupService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			backupService
				.CreateBackupAsync(Arg.Any<CancellationToken>())
				.Returns(DatabaseFactory.CreateDatabaseBackup(Substitute.For<IFileEraser>(), Substitute.For<IFileSystem>()));

			builder.RegisterInstance(backupService);
		});

		BackedUpWriter sut = mock.Create<BackedUpWriter>();

		// Act
		bool result = await sut.WriteAsync(() => Task.FromResult(true));

		// Assert
		result
			.Should()
			.BeTrue();

		await backupService
			.DidNotReceiveWithAnyArgs()
			.RestoreFromBackupAsync(default!, default);
	}

	/// <summary>
	/// <see cref="BackedUpWriter.WriteAsync" />: a rollback that fails goes to the reporter of database failures.
	/// </summary>
	[Test]
	public async Task WriteAsync_Reports_A_Failed_Rollback()
	{
		// Arrange
		InvalidOperationException failure = new();

		IDbFailureReporter failureReporter = Substitute.For<IDbFailureReporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbBackupService backupService = Substitute.For<IDbBackupService>();

			backupService
				.CreateBackupAsync(Arg.Any<CancellationToken>())
				.Returns(DatabaseFactory.CreateDatabaseBackup(Substitute.For<IFileEraser>(), Substitute.For<IFileSystem>()));

			backupService
				.RestoreFromBackupAsync(default!, default)
				.ThrowsAsyncForAnyArgs(failure);

			builder.RegisterInstance(backupService);

			builder.RegisterInstance(failureReporter);
		});

		BackedUpWriter sut = mock.Create<BackedUpWriter>();

		// Act
		bool result = await sut.WriteAsync(() => Task.FromResult(false));

		// Assert
		result
			.Should()
			.BeFalse();

		failureReporter
			.Received(1)
			.Report(failure, Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="BackedUpWriter.WriteAsync" />: a write that answers <c>false</c> or throws brings the database back to the
	/// copy without the token of the caller, which is cancelled, and the exception goes on.
	/// </summary>
	[Test]
	public async Task WriteAsync_Rolls_Back_A_Failed_Write([Values] bool doesWriteThrow)
	{
		// Arrange
		using DatabaseBackup backup = DatabaseFactory.CreateDatabaseBackup(Substitute.For<IFileEraser>(), Substitute.For<IFileSystem>());

		IDbBackupService backupService = Substitute.For<IDbBackupService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			backupService
				.CreateBackupAsync(Arg.Any<CancellationToken>())
				.Returns(backup);

			builder.RegisterInstance(backupService);
		});

		BackedUpWriter sut = mock.Create<BackedUpWriter>();

		using CancellationTokenSource cancellation = new();

		await cancellation.CancelAsync();

		// Act
		Func<Task<bool>> act = () => sut.WriteAsync(
			() => doesWriteThrow
				? throw new InvalidOperationException()
				: Task.FromResult(false),
			cancellation.Token);

		// Assert
		if (doesWriteThrow)
		{
			await act
				.Should()
				.ThrowAsync<InvalidOperationException>();
		}
		else
		{
			(await act())
				.Should()
				.BeFalse();
		}

		await backupService
			.Received(1)
			.RestoreFromBackupAsync(backup.FilePath, CancellationToken.None);
	}

	/// <summary>
	/// <see cref="BackedUpWriter.WriteAsync" />: without a copy of the database the write does not run, the answer is
	/// <c>false</c>, and an error is shown, whether the copy failed or came out empty.
	/// </summary>
	[Test]
	public async Task WriteAsync_Runs_No_Write_Without_A_Copy([Values] bool doesCopyThrow)
	{
		// Arrange
		bool isRun = false;

		INotificationService notification = Substitute.For<INotificationService>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbBackupService backupService = Substitute.For<IDbBackupService>();

			if (doesCopyThrow)
			{
				backupService
					.CreateBackupAsync(Arg.Any<CancellationToken>())
					.ThrowsAsync(new InvalidOperationException());
			}
			else
			{
				// No copy could be made.
				backupService
					.CreateBackupAsync(Arg.Any<CancellationToken>())
					.Returns((DatabaseBackup?)null);
			}

			builder.RegisterInstance(backupService);

			builder.RegisterInstance(notification);
		});

		BackedUpWriter sut = mock.Create<BackedUpWriter>();

		// Act
		bool result = await sut.WriteAsync(() =>
		{
			isRun = true;

			return Task.FromResult(true);
		});

		// Assert
		result
			.Should()
			.BeFalse();

		isRun
			.Should()
			.BeFalse();

		notification
			.Received(1)
			.ShowErrorSnackbar(Arg.Any<string>(), Arg.Any<string>());
	}
	#endregion
}
