using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Hierarchy.Favorites.Messages;
using DataOrganizer.Security.Enums;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Security.Interfaces;
using DataOrganizer.Security.UnitTests.TestHelpers.Factories;
using DataOrganizer.SystemIntegration.Clipboard.Enums;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using NSubstitute;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.Clipboard.Services;

/// <summary>
/// Tests of <see cref="ClipboardHistoryUnlocker" /> type.
/// </summary>
[TestFixture]
internal sealed class ClipboardHistoryUnlockerTests
{
	#region Methods
	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: a wrong password is asked for again, until the history
	/// opens.
	/// </summary>
	[Test]
	public async Task UnlockIfRequiredAsync_Asks_Again_After_A_Wrong_Password()
	{
		// Arrange
		IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogUnlock persistence = Substitute.For<IClipboardLogUnlock>();

			persistence
				.RequiresUnlock
				.Returns(true);

			persistence
				.HasPassword
				.Returns(true);

			persistence
				.TryUnlockAndMergeAsync(Arg.Any<PinnedBuffer>())
				.Returns(ClipboardLogStatus.WrongPassword, ClipboardLogStatus.Unlocked);

			passwordPrompt
				.RequestPasswordAsync(Arg.Any<string>())
				.ReturnsForAnyArgs(_ => SecretFactory.CreateRandomSecret());

			builder.RegisterInstance(persistence);

			builder.RegisterInstance(passwordPrompt);
		});

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		await passwordPrompt.Received(2).RequestPasswordAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<PasswordPromptMode>());
	}

	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: the first password of the saved history is created
	/// with a confirmation, a later one is only checked.
	/// </summary>
	[TestCase(false, PasswordPromptMode.Create)]
	[TestCase(true, PasswordPromptMode.Verify)]
	public async Task UnlockIfRequiredAsync_Asks_For_The_History_Password(bool hasPassword, PasswordPromptMode expected)
	{
		// Arrange
		IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogUnlock persistence = Substitute.For<IClipboardLogUnlock>();

			persistence
				.RequiresUnlock
				.Returns(true);

			persistence
				.HasPassword
				.Returns(hasPassword);

			// A cancelled prompt leaves the session in memory, which is enough to reach the assert.
			passwordPrompt
				.RequestPasswordAsync(Arg.Any<string>())
				.ReturnsForAnyArgs(new PinnedSecret(length: 0));

			builder.RegisterInstance(persistence);

			builder.RegisterInstance(passwordPrompt);
		});

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		await passwordPrompt.Received(1).RequestPasswordAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<string>(),
			expected);
	}

	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: a history that is not locked asks for no password.
	/// </summary>
	[Test]
	public async Task UnlockIfRequiredAsync_Asks_Nothing_Without_A_Locked_History()
	{
		// Arrange
		IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(passwordPrompt));

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		await passwordPrompt.DidNotReceive().RequestPasswordAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<PasswordPromptMode>());
	}

	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: the favorites open before the password of a locked
	/// history is asked for, as their window shows a dialog only over them; a history that is not locked opens none.
	/// </summary>
	[Test]
	public async Task UnlockIfRequiredAsync_Opens_The_Favorites_For_The_Password([Values] bool isLocked)
	{
		// Arrange
		string[] expected = isLocked ? ["favorites", "password"] : [];

		List<string> steps = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogUnlock persistence = Substitute.For<IClipboardLogUnlock>();

			IMessenger messenger = new StrongReferenceMessenger();

			IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

			messenger.Register<ShowFavoritesMessage>(this, (_, _) => steps.Add("favorites"));

			persistence
				.RequiresUnlock
				.Returns(isLocked);

			passwordPrompt
				.RequestPasswordAsync(Arg.Any<string>())
				.ReturnsForAnyArgs(_ =>
				{
					steps.Add("password");

					return new PinnedSecret(length: 0);
				});

			builder.RegisterInstance(messenger);

			builder.RegisterInstance(passwordPrompt);

			builder.RegisterInstance(persistence);
		});

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		steps
			.Should()
			.Equal(expected);
	}

	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: a damaged history is not asked for again, as no
	/// password fixes it.
	/// </summary>
	[Test]
	public async Task UnlockIfRequiredAsync_Stops_Asking_For_A_Damaged_History()
	{
		// Arrange
		IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IClipboardLogUnlock persistence = Substitute.For<IClipboardLogUnlock>();

			persistence
				.RequiresUnlock
				.Returns(true);

			persistence
				.HasPassword
				.Returns(true);

			persistence
				.TryUnlockAndMergeAsync(Arg.Any<PinnedBuffer>())
				.Returns(ClipboardLogStatus.Damaged, ClipboardLogStatus.Unlocked);

			passwordPrompt
				.RequestPasswordAsync(Arg.Any<string>())
				.ReturnsForAnyArgs(_ => SecretFactory.CreateRandomSecret());

			builder.RegisterInstance(persistence);

			builder.RegisterInstance(passwordPrompt);
		});

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		await passwordPrompt.Received(1).RequestPasswordAsync(
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<string>(),
			Arg.Any<PasswordPromptMode>());
	}

	/// <summary>
	/// <see cref="ClipboardHistoryUnlocker.UnlockIfRequiredAsync" />: a cancelled prompt tries no unlock, so no history
	/// key is made with an empty password.
	/// </summary>
	[Test]
	public async Task UnlockIfRequiredAsync_Tries_No_Unlock_When_The_Prompt_Is_Cancelled()
	{
		// Arrange
		IClipboardLogUnlock persistence = Substitute.For<IClipboardLogUnlock>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IPasswordPrompt passwordPrompt = Substitute.For<IPasswordPrompt>();

			persistence
				.RequiresUnlock
				.Returns(true);

			// The history has no password yet, so an unlock would create its key.
			persistence
				.HasPassword
				.Returns(false);

			passwordPrompt
				.RequestPasswordAsync(Arg.Any<string>())
				.ReturnsForAnyArgs(new PinnedSecret(length: 0));

			builder.RegisterInstance(persistence);

			builder.RegisterInstance(passwordPrompt);
		});

		ClipboardHistoryUnlocker sut = mock.Create<ClipboardHistoryUnlocker>();

		// Act
		await sut.UnlockIfRequiredAsync();

		// Assert
		await persistence
			.DidNotReceive()
			.TryUnlockAndMergeAsync(Arg.Any<PinnedBuffer>());
	}
	#endregion
}
