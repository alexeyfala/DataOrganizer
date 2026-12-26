using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.SystemIntegration.FileExecution.Services;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using System;
using System.IO;
using System.IO.Abstractions;
using System.Threading.Tasks;
using Testably.Abstractions.Testing;
using TimeProvider = System.TimeProvider;

namespace DataOrganizer.SystemIntegration.UnitTests.FileExecution.Services;

/// <summary>
/// Tests of <see cref="ExecutionSandbox" /> type.
/// </summary>
[TestFixture]
internal sealed class ExecutionSandboxTests
{
	#region Data
	/// <summary>
	/// Path of the sandbox used in the tests.
	/// </summary>
	private static readonly string DirectoryPath = TestPath.Combine("Sandbox");
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ExecutionSandbox.EraseAsync" />: overwrites and deletes the folder left by the previous session.
	/// </summary>
	[Test]
	public async Task EraseAsync_Erases_The_Folder()
	{
		// Arrange
		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			MockFileSystem fileSystem = new();

			appEnvironment
				.SandboxDirectoryPath
				.Returns(DirectoryPath);

			fileSystem
				.Directory
				.CreateDirectory(DirectoryPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		ExecutionSandbox sut = mock.Create<ExecutionSandbox>();

		// Act
		await sut.EraseAsync();

		// Assert
		fileEraser
			.Received(1)
			.EraseAndDeleteDirectory(DirectoryPath);
	}

	/// <summary>
	/// <see cref="ExecutionSandbox.EraseAsync" />: a folder that stays locked is taken ten times, a pause apart, and then
	/// left.
	/// </summary>
	[Test]
	public async Task EraseAsync_Gives_Up_After_Ten_Attempts_A_Pause_Apart()
	{
		// Arrange
		TimeSpan pause = TimeSpan.FromMilliseconds(300);

		FakeTimeProvider time = new();

		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			MockFileSystem fileSystem = new();

			appEnvironment
				.SandboxDirectoryPath
				.Returns(DirectoryPath);

			fileSystem
				.Directory
				.CreateDirectory(DirectoryPath);

			fileEraser
				.When(x => x.EraseAndDeleteDirectory(DirectoryPath))
				.Throw(new IOException());

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder.RegisterInstance<TimeProvider>(time);
		});

		ExecutionSandbox sut = mock.Create<ExecutionSandbox>();

		// Act
		Task task = sut.EraseAsync();

		// Assert
		// The second attempt waits for the pause.
		fileEraser
			.Received(1)
			.EraseAndDeleteDirectory(DirectoryPath);

		for (int i = 0; i < 9; i++)
		{
			await Task.Run(() => time.Advance(pause));
		}

		task.IsCompleted
			.Should()
			.BeTrue();

		await task;

		fileEraser
			.Received(10)
			.EraseAndDeleteDirectory(DirectoryPath);
	}

	/// <summary>
	/// <see cref="ExecutionSandbox.EraseAsync" />: a locked folder is taken again after a pause.
	/// </summary>
	[Test]
	public async Task EraseAsync_Repeats_The_Attempt_For_A_Locked_Folder()
	{
		// Arrange
		int attempts = 0;

		FakeTimeProvider time = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			IFileEraser fileEraser = Substitute.For<IFileEraser>();

			MockFileSystem fileSystem = new();

			appEnvironment
				.SandboxDirectoryPath
				.Returns(DirectoryPath);

			fileSystem
				.Directory
				.CreateDirectory(DirectoryPath);

			fileEraser
				.When(x => x.EraseAndDeleteDirectory(DirectoryPath))
				.Do(_ =>
				{
					attempts++;

					if (attempts == 1)
					{
						throw new IOException();
					}
				});

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder.RegisterInstance<TimeProvider>(time);
		});

		ExecutionSandbox sut = mock.Create<ExecutionSandbox>();

		// Act
		Task task = sut.EraseAsync();

		time.Advance(TimeSpan.FromSeconds(1));

		await task.WithHangLimitAsync();

		// Assert
		attempts
			.Should()
			.Be(2);
	}

	/// <summary>
	/// <see cref="ExecutionSandbox.EraseAsync" />: a folder that does not exist is left alone.
	/// </summary>
	[Test]
	public async Task EraseAsync_Skips_A_Missing_Folder()
	{
		// Arrange
		IFileEraser fileEraser = Substitute.For<IFileEraser>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			MockFileSystem fileSystem = new();

			appEnvironment
				.SandboxDirectoryPath
				.Returns(DirectoryPath);

			builder.RegisterInstance(appEnvironment);

			builder.RegisterInstance(fileEraser);

			builder.RegisterInstance<IFileSystem>(fileSystem);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		ExecutionSandbox sut = mock.Create<ExecutionSandbox>();

		// Act
		await sut.EraseAsync();

		// Assert
		fileEraser
			.DidNotReceive()
			.EraseAndDeleteDirectory(Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="ExecutionSandbox.GetFileDirectoryPath" />: every file gets a folder of its own inside the sandbox.
	/// </summary>
	[Test]
	public void GetFileDirectoryPath_Points_Inside_The_Sandbox()
	{
		// Arrange
		Guid fileId = Guid.NewGuid();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IAppEnvironment appEnvironment = Substitute.For<IAppEnvironment>();

			appEnvironment
				.SandboxDirectoryPath
				.Returns(DirectoryPath);

			builder.RegisterInstance(appEnvironment);

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		ExecutionSandbox sut = mock.Create<ExecutionSandbox>();

		// Act
		string directoryPath = sut.GetFileDirectoryPath(fileId);

		// Assert
		directoryPath
			.Should()
			.Be(Path.Combine(DirectoryPath, fileId.ToString()));
	}
	#endregion
}
