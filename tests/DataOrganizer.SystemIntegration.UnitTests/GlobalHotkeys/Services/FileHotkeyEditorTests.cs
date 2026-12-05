using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using DataOrganizer.Database.Entities.Models;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Database.Repository.Interfaces.Database;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Fakes;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Enums;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Extensions;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Services;
using DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.TestHelpers.Factories;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.TestSupport.Dto;
using MapsterMapper;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.Services;

/// <summary>
/// Tests of <see cref="FileHotkeyEditor" /> type.
/// </summary>
[TestFixture]
internal sealed class FileHotkeyEditorTests
{
	#region Methods
	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: a database that answers on another thread leaves the new hotkeys of
	/// the file to the context of the caller.
	/// </summary>
	[Test]
	public void OverwriteAsync_Answered_On_Another_Thread_Rewrites_The_Hotkeys_Through_The_Context_Of_The_Caller()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(2));

		TaskCompletionSource<HotkeyEntity[]> answer = new();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.ReplaceHotkeysAsync(dto.Id, Arg.Any<KeyStroke[]>(), Arg.Any<CancellationToken>())
				.Returns(answer.Task);

			// A substitute maps the empty result into an empty list, where a Moq fake gives null.
			builder.RegisterInstance(Substitute.For<IMapper>());

			builder.RegisterInstance(dbAccess);
		});

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		List<SynchronizationContext?> rewrittenOn = [];

		dto.Hotkeys.CollectionChanged += (_, _) => rewrittenOn.Add(SynchronizationContext.Current);

		QueueingSynchronizationContext context = new();

		SynchronizationContext? previous = SynchronizationContext.Current;

		SynchronizationContext.SetSynchronizationContext(context);

		try
		{
			// Act
			_ = sut.OverwriteAsync(dto, [.. KeyStrokeFactory.CreateKeyStrokes(3)], []);

			Task
				.Run(() => answer.SetResult([]))
				.Wait();

			context.RunPosted();
		}
		finally
		{
			SynchronizationContext.SetSynchronizationContext(previous);
		}

		// Assert
		rewrittenOn
			.Should()
			.Equal(context);
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: an empty sequence clears the file's hotkeys, deletes them in the database, and returns EmptySequence.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Deletes_Hotkeys_In_Database_And_Returns_EmptySequence()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(5));

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// A substitute maps the empty result into an empty list, where a Moq fake gives null.
			builder.RegisterInstance(Substitute.For<IMapper>());

			builder.RegisterInstance(dbAccess);
		});

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, [], []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.EmptySequence);

		dto.Hotkeys
			.Should()
			.BeEmpty();

		await dbAccess
			.Received(1)
			.ReplaceHotkeysAsync(dto.Id, Arg.Is<KeyStroke[]>(x => x.Length == 0));
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: a write the database fails leaves the hotkeys of the file in the
	/// session as they were, and the failure goes to the reporter of database failures.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Keeps_The_Hotkeys_When_The_Database_Fails()
	{
		// Arrange
		InvalidOperationException failure = new();

		HotkeyDto[] oldHotkeys = [.. HotkeyFactory.CreateHotkeyDtos(2)];

		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(oldHotkeys);

		IDbFailureReporter failureReporter = Substitute.For<IDbFailureReporter>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDbAccess dbAccess = Substitute.For<IDbAccess>();

			dbAccess
				.ReplaceHotkeysAsync(dto.Id, Arg.Any<KeyStroke[]>())
				.ThrowsAsync(failure);

			builder.RegisterInstance(dbAccess);

			builder.RegisterInstance(failureReporter);
		});

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, [.. KeyStrokeFactory.CreateKeyStrokes(3)], []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.ExceptionThrown);

		dto.Hotkeys
			.Should()
			.Equal(oldHotkeys);

		failureReporter
			.Received(1)
			.Report(failure, Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: hotkeys already used by another file return AlreadyInUse.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Returns_AlreadyInUse()
	{
		// Arrange
		KeyStroke[] newHotkeys = [.. KeyStrokeFactory.CreateKeyStrokes(5)];

		FileDto owner = ItemDtoFactory.CreateFileDto();

		owner
			.Hotkeys
			.AddRange(newHotkeys.ToHotkeyDtos());

		using AutoMock mock = AutoMock.GetLoose();

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		ExplorerItemDtoBase[] hierarchy = [owner];

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(ItemDtoFactory.CreateFileDto(), newHotkeys, hierarchy);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.AlreadyInUse);
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: new hotkeys are saved to the database and the file, and Rewritten is returned.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Returns_Rewritten()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] newHotkeys = [.. KeyStrokeFactory.CreateKeyStrokes(5)];

		IDbAccess dbAccess = Substitute.For<IDbAccess>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IMapper mapper = Substitute.For<IMapper>();

			mapper
				.Map<HotkeyEntity[], HotkeyDto[]>(Arg.Any<HotkeyEntity[]>())
				.Returns([.. HotkeyFactory.CreateHotkeyDtos(newHotkeys.Length)]);

			builder.RegisterInstance(mapper);

			builder.RegisterInstance(dbAccess);
		});

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, newHotkeys, []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.Rewritten);

		dto.Hotkeys
			.Should()
			.HaveCount(newHotkeys.Length);

		await dbAccess
			.Received(1)
			.ReplaceHotkeysAsync(dto.Id, newHotkeys);
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: hotkeys that differ from the file's only in the modifiers are not
	/// the same, and Rewritten is returned.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Returns_Rewritten_When_Only_Modifiers_Differ()
	{
		// Arrange
		KeyStroke[] newHotkeys = [.. KeyStrokeFactory.CreateKeyStrokes(1)];

		KeyStroke[] oldHotkeys = [newHotkeys[0] with { Mask = RandomValues.CreateEnumValueExcept(newHotkeys[0].Mask) }];

		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(oldHotkeys.ToHotkeyDtos());

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// A substitute maps the saved hotkeys into an empty list, where a Moq fake gives null.
			builder.RegisterInstance(Substitute.For<IMapper>());
		});

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, newHotkeys, []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.Rewritten);
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: passing the file's existing hotkeys returns SameHotkeys.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Returns_SameHotkeys()
	{
		// Arrange
		KeyStroke[] newHotkeys = [.. KeyStrokeFactory.CreateKeyStrokes(5)];

		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(newHotkeys.ToHotkeyDtos());

		using AutoMock mock = AutoMock.GetLoose();

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, newHotkeys, []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.SameHotkeys);
	}

	/// <summary>
	/// <see cref="FileHotkeyEditor.OverwriteAsync" />: the file's stored hotkeys of the same keys are the same whatever
	/// their ids, and SameHotkeys is returned.
	/// </summary>
	[Test]
	public async Task OverwriteAsync_Returns_SameHotkeys_When_Only_Ids_Differ()
	{
		// Arrange
		KeyStroke[] newHotkeys = [.. KeyStrokeFactory.CreateKeyStrokes(5)];

		FileDto dto = ItemDtoFactory.CreateFileDto();

		dto
			.Hotkeys
			.AddRange(newHotkeys.ToHotkeyDtos(id: Guid.NewGuid(), ownerId: dto.Id));

		using AutoMock mock = AutoMock.GetLoose();

		FileHotkeyEditor sut = mock.Create<FileHotkeyEditor>();

		// Act
		OverwriteHotkeysOutcome result = await sut.OverwriteAsync(dto, newHotkeys, []);

		// Assert
		result
			.Should()
			.Be(OverwriteHotkeysOutcome.SameHotkeys);
	}
	#endregion
}
