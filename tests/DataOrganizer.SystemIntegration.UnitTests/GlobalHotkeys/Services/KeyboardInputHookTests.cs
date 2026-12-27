using Autofac;
using Autofac.Extras.Moq;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Database.Repository.Dto;
using DataOrganizer.Documents.Editor.Dto;
using DataOrganizer.Documents.FileContents.Dto;
using DataOrganizer.Documents.FileContents.Enums;
using DataOrganizer.Documents.FileContents.Interfaces;
using DataOrganizer.Documents.FileContents.Services;
using DataOrganizer.Hierarchy.Dto;
using DataOrganizer.Hierarchy.Enums;
using DataOrganizer.Hierarchy.Interfaces;
using DataOrganizer.Hierarchy.UnitTests.TestHelpers.Factories;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Constants;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using DataOrganizer.Shared.Services;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.Clipboard.Interfaces;
using DataOrganizer.SystemIntegration.Clipboard.Services;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Helpers;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Messages;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Services;
using DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.TestHelpers.Factories;
using DataOrganizer.TestSupport.Common;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using SharpHook;
using SharpHook.Data;
using SharpHook.Testing;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataOrganizer.SystemIntegration.UnitTests.GlobalHotkeys.Services;

/// <summary>
/// Tests of <see cref="KeyboardInputHook" /> type.
/// </summary>
[TestFixture]
internal sealed class KeyboardInputHookTests
{
	#region Data
	/// <summary>
	/// A paragraph of placeholder text.
	/// </summary>
	private const string LoremIpsum =
		"Excepturi fugiat quia nulla nostrum aut eum qui rerum consectetur. Veritatis tenetur adipisci iste sapiente aut. Quos quas cum odio animi. Soluta amet est quis similique quidem.";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="KeyboardInputHook(IDispatcherAccessor, IGlobalHookControl, IHotkeyContentCopier, Serilog.ILogger, IMessenger, ISessionHierarchy, ITaskExceptionHandler, TimeProvider)" />:
	/// the hook listens for the released keys that the messenger carries.
	/// </summary>
	[Test]
	public void Constructor_Listens_For_The_Released_Keys()
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);
		});

		_ = mock.Create<KeyboardInputHook>();

		// Act
		messenger.Send(new GlobalKeyReleasedMessage(EventMask.LeftCtrl, KeyCode.VcA));

		// Assert
		exceptionHandler
			.Received(1)
			.Watch(Arg.Any<Task>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.Dispose" />: the tracked hierarchy is cleared and the shared hook stays alive.
	/// </summary>
	[Test]
	public void Dispose_Clears_State_And_Keeps_Hook()
	{
		// Arrange
		TestGlobalHook hook = new();

		using AutoMock mock = AutoMock.GetLoose();

		GlobalHookRunner runner = mock.Create<GlobalHookRunner>(TypedParameter.From<IGlobalHook>(hook));

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>(TypedParameter.From<IGlobalHookControl>(runner));

		sut.Hierarchy = ItemDtoFactory.CreateFileDtos(5);

		// Act
		sut.Dispose();

		// Assert
		hook.IsDisposed
			.Should()
			.BeFalse();

		sut.Hierarchy
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.Dispose" />: a disposed hook refuses to start tracking.
	/// </summary>
	[Test]
	public async Task Dispose_Refuses_A_Later_Start()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		// Act
		sut.Dispose();

		// Assert
		Func<Task> start = sut.StartTrackingAsync;

		await start
			.Should()
			.ThrowAsync<ObjectDisposedException>();
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.Dispose" />: a disposed hook no longer listens for the released keys.
	/// </summary>
	[Test]
	public void Dispose_Stops_Listening_For_The_Released_Keys()
	{
		// Arrange
		StrongReferenceMessenger messenger = new();

		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder
				.RegisterInstance(messenger)
				.As<IMessenger>();

			builder.RegisterInstance(exceptionHandler);
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		// Act
		sut.Dispose();

		// Assert
		messenger.Send(new GlobalKeyReleasedMessage(EventMask.LeftCtrl, KeyCode.VcA));

		exceptionHandler
			.DidNotReceive()
			.Watch(Arg.Any<Task>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: the keys of a hotkey that fired do not start the next one.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Clears_The_Input_After_A_Hotkey_Fires()
	{
		// Arrange
		FileDto fired = CreateFileDto(KeyCode.VcQ);

		FileDto longer = CreateFileDto(KeyCode.VcQ, KeyCode.VcA);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The clock stands still, so no pause breaks the input.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [fired, longer];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await hotkeyContentCopier
			.Received(1)
			.CopyAsync(fired);

		await hotkeyContentCopier
			.DidNotReceive()
			.CopyAsync(longer);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a key typed without a modifier ends the hotkey being typed,
	/// whichever lock is on.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Clears_The_Input_On_A_Key_Without_Modifiers([Values(EventMask.None, EventMask.CapsLock, EventMask.NumLock, EventMask.ScrollLock)] EventMask lockState)
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ, KeyCode.VcA);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The clock stands still, so no pause breaks the input.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Act
		await sut.HandleKeyReleasedAsync(lockState, KeyCode.VcK);

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await hotkeyContentCopier
			.DidNotReceive()
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey of a file without text puts nothing in the clipboard.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Copies_Nothing_From_An_Empty_File()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(dto, Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = [],
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await clipboard
			.DidNotReceive()
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey of a file whose contents fail their check puts
	/// nothing in the clipboard.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Copies_Nothing_From_Damaged_Contents()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(dto, Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Status = FileContentsStatus.Damaged
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await clipboard
			.DidNotReceive()
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey of a file whose contents are not text puts nothing
	/// in the clipboard.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Copies_Nothing_That_Is_Not_Text()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		const KeyCode code = KeyCode.VcA;

		const EventMask mask = EventMask.LeftCtrl;

		KeyStroke[] keyStrokes =
		[
			new()
			{
				Code = code,
				Mask = mask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			// The start of a PNG image
			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D],
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		// Assert
		await clipboard
			.DidNotReceive()
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<bool>(), Arg.Any<bool>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey copies the text in the encoding of the file, without
	/// its byte order mark.
	/// </summary>
	[TestCase(new byte[] { 0xEF, 0xBB, 0xBF, 0x48, 0x69 })]
	[TestCase(new byte[] { 0xFF, 0xFE, 0x48, 0x00, 0x69, 0x00 })]
	public async Task HandleKeyReleasedAsync_Copies_The_Text_In_Its_Encoding(byte[] contents)
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		const KeyCode code = KeyCode.VcA;

		const EventMask mask = EventMask.LeftCtrl;

		KeyStroke[] keyStrokes =
		[
			new()
			{
				Code = code,
				Mask = mask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = contents,
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync("Hi", html: null, rtf: null, isSensitive: false, isRestored: false);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey copies the text in the encoding chosen for the file
	/// rather than in the one found from its contents.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Copies_The_Text_In_The_Chosen_Encoding()
	{
		// Arrange
		const string text = "Привет, мир";

		FileDto dto = ItemDtoFactory.CreateFileDto(editorState: new SystemTextJsonSerializer().Serialize(new FileEditorState
		{
			Encoding = "cp866"
		}));

		const KeyCode code = KeyCode.VcA;

		const EventMask mask = EventMask.LeftCtrl;

		KeyStroke[] keyStrokes =
		[
			new()
			{
				Code = code,
				Mask = mask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = CodePagesEncodingProvider.Instance.GetEncoding(866)!.GetBytes(text),
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<SystemTextJsonSerializer>()
				.As<IJsonSerializer>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(text, html: null, rtf: null, isSensitive: false, isRestored: false);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a hotkey pressed again fires at once while its copy still
	/// waits, as for a password, and is not kept until the copy ends.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Fires_A_Hotkey_Again_While_Its_Copy_Runs()
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			TaskCompletionSource endless = new();

			hotkeyContentCopier
				.CopyAsync(dto)
				.Returns(endless.Task);

			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		_ = sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		_ = sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Assert
		await hotkeyContentCopier
			.Received(2)
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: the lock states count neither in the typed keys nor in the
	/// stored hotkey.
	/// </summary>
	[TestCase(EventMask.LeftCtrl, EventMask.LeftCtrl | EventMask.CapsLock)]
	[TestCase(EventMask.LeftCtrl | EventMask.CapsLock, EventMask.LeftCtrl)]
	public async Task HandleKeyReleasedAsync_Fires_A_Hotkey_Whatever_The_Lock_State(EventMask storedMask, EventMask typedMask)
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = storedMask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = TextDefaults.Encoding.GetBytes(LoremIpsum),
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(typedMask, KeyCode.VcA);

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: false, isRestored: false);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a file added to the tracked hierarchy fires its hotkey at once.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Fires_The_Hotkey_Of_A_File_Added_During_Tracking()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		ObservableCollection<ExplorerItemDtoBase> hierarchy = [];

		IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			// Contents that fail their check end the copy right after the read.
			fileContentsReader
				.ReadAsync(dto, Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Status = FileContentsStatus.Damaged
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = hierarchy;

		hierarchy.Add(dto);

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await fileContentsReader
			.Received(1)
			.ReadAsync(dto, Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: protected contents are flagged sensitive.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Flags_Sensitive_When_Encrypted()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto(encryptionStatus: EncryptionStatus.Decrypted);

		const KeyCode code = KeyCode.VcA;

		const EventMask mask = EventMask.LeftCtrl;

		KeyStroke[] keyStrokes =
		[
			new()
			{
				Code = code,
				Mask = mask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = TextDefaults.Encoding.GetBytes(LoremIpsum),
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: true, isRestored: false);

		await clipboard
			.DidNotReceive()
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: false, isRestored: false);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: the input keeps the latest keys up to the longest hotkey,
	/// and the oldest key gives way to a new one, so a longer hotkey never fires.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Keeps_Only_The_Latest_Strokes()
	{
		// Arrange
		KeyCode[] codes =
		[
			.. new[]
			{
				KeyCode.VcA,
				KeyCode.VcB,
				KeyCode.VcC,
				KeyCode.VcD,
				KeyCode.VcE,
				KeyCode.VcF,
				KeyCode.VcG,
				KeyCode.VcH,
				KeyCode.VcI,
				KeyCode.VcJ
			}.Take(HotkeyLimits.MaxHotkeys + 1)
		];

		FileDto dto = CreateFileDto(codes);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The clock stands still, so no pause breaks the input.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		foreach (KeyCode code in codes)
		{
			await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, code);
		}

		// Assert
		await hotkeyContentCopier
			.DidNotReceive()
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a released modifier or lock key neither adds a key nor ends
	/// the hotkey being typed.
	/// </summary>
	[TestCase(KeyCode.VcLeftControl, EventMask.None)]
	[TestCase(KeyCode.VcLeftShift, EventMask.LeftCtrl)]
	[TestCase(KeyCode.VcCapsLock, EventMask.LeftCtrl)]
	public async Task HandleKeyReleasedAsync_Keeps_The_Input_On_A_Modifier_Key(KeyCode code, EventMask mask)
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ, KeyCode.VcA);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The clock stands still, so no pause breaks the input.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await hotkeyContentCopier
			.Received(1)
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a long pause between two keys starts a new hotkey.
	/// </summary>
	[TestCase(2.5, 1)]
	[TestCase(3.5, 0)]
	public async Task HandleKeyReleasedAsync_Keeps_The_Input_Only_Within_The_Pause(double pause, int copyCount)
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ, KeyCode.VcA);

		FakeTimeProvider time = new();

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder.RegisterInstance<TimeProvider>(time);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		time.Advance(TimeSpan.FromSeconds(pause));

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await hotkeyContentCopier
			.Received(copyCount)
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a matching hotkey copies the decrypted contents to the clipboard and shows a toast.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Sets_Text_To_Clipboard()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		const KeyCode code = KeyCode.VcA;

		const EventMask mask = EventMask.LeftCtrl;

		KeyStroke[] keyStrokes =
		[
			new()
			{
				Code = code,
				Mask = mask
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		IClipboardAccessor clipboard = Substitute.For<IClipboardAccessor>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = TextDefaults.Encoding.GetBytes(LoremIpsum),
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder.RegisterInstance(clipboard);

			builder
				.RegisterType<ClipboardTextWriter>()
				.As<IClipboardTextWriter>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(mask, code);

		// Assert
		await clipboard
			.Received(1)
			.SetTextAsync(Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(), isSensitive: false, isRestored: false);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: a file removed from the tracked hierarchy no longer fires its hotkey.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Skips_A_File_Removed_During_Tracking()
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		ObservableCollection<ExplorerItemDtoBase> hierarchy = [dto];

		IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = hierarchy;

		hierarchy.Remove(dto);

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await fileContentsReader
			.DidNotReceive()
			.ReadAsync(Arg.Any<FileDto>(), Arg.Any<string>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.HandleKeyReleasedAsync" />: the decrypted contents are wiped once their text is read.
	/// </summary>
	[Test]
	public async Task HandleKeyReleasedAsync_Zeroes_The_Decrypted_Contents([Values(EncryptionStatus.Encrypted, EncryptionStatus.Decrypted)] EncryptionStatus encryptionStatus)
	{
		// Arrange
		FileDto dto = ItemDtoFactory.CreateFileDto(encryptionStatus: encryptionStatus);

		KeyStroke[] hotkey =
		[
			new()
			{
				Code = KeyCode.VcA,
				Mask = EventMask.LeftCtrl
			}
		];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(hotkey));

		byte[] decrypted = TextDefaults
			.Encoding
			.GetBytes(LoremIpsum);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IFileContentsReader fileContentsReader = Substitute.For<IFileContentsReader>();

			fileContentsReader
				.ReadAsync(dto, Arg.Any<string>())
				.Returns(new FileContentsReading
				{
					Contents = decrypted,
					Status = FileContentsStatus.Opened
				});

			builder.RegisterInstance(fileContentsReader);

			builder
				.RegisterType<FileTextReader>()
				.As<IFileTextReader>();

			builder
				.RegisterType<FileTextCopier>()
				.As<IFileTextCopier>();

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<HotkeyContentCopier>()
				.As<IHotkeyContentCopier>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		// Act
		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		decrypted
			.Should()
			.OnlyContain(static x => x == 0);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.Receive" />: a released key message is handed to the asynchronous handler.
	/// </summary>
	[Test]
	public void Receive_Hands_Message_To_Handler()
	{
		// Arrange
		ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

		using AutoMock mock = AutoMock.GetLoose(builder => builder.RegisterInstance(exceptionHandler));

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		// Act
		sut.Receive(new GlobalKeyReleasedMessage(EventMask.LeftCtrl, KeyCode.VcA));

		// Assert
		exceptionHandler
			.Received(1)
			.Watch(Arg.Any<Task>());
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StartTrackingAsync" />: the hook is started and the tree of the work session is
	/// tracked.
	/// </summary>
	[Test]
	public async Task StartTrackingAsync_Starts_Hook()
	{
		// Arrange
		TestGlobalHook hook = new();

		ObservableCollection<ExplorerItemDtoBase> hierarchy = [];

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			sessionHierarchy
				.Hierarchy
				.Returns(hierarchy);

			builder.RegisterInstance(sessionHierarchy);
		});

		GlobalHookRunner runner = mock.Create<GlobalHookRunner>(TypedParameter.From<IGlobalHook>(hook));

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>(TypedParameter.From<IGlobalHookControl>(runner));

		// Act
		await sut.StartTrackingAsync();

		// Assert
		sut.IsRunning
			.Should()
			.BeTrue();

		sut.Hierarchy
			.Should()
			.BeSameAs(hierarchy);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StartTrackingAsync" />: a hook that did not start leaves the tree of the work session
	/// untracked.
	/// </summary>
	[Test]
	public async Task StartTrackingAsync_Tracks_No_Tree_When_The_Hook_Does_Not_Run()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			ISessionHierarchy sessionHierarchy = Substitute.For<ISessionHierarchy>();

			sessionHierarchy
				.Hierarchy
				.Returns([]);

			builder.RegisterInstance(sessionHierarchy);
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		// Act
		await sut.StartTrackingAsync();

		// Assert
		sut.Hierarchy
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StopTrackingAsync" />: the tracking stops while a copy still waits, as for a password that
	/// a closed window will never give, so the exit of the application does not wait for it.
	/// </summary>
	[Test]
	public async Task StopTrackingAsync_Does_Not_Wait_For_A_Running_Copy()
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ);

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

			TaskCompletionSource endless = new();

			hotkeyContentCopier
				.CopyAsync(dto)
				.Returns(endless.Task);

			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		_ = sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Act
		Func<Task> stop = () => sut
			.StopTrackingAsync()
			.WithHangLimitAsync();

		// Assert
		await stop
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StopTrackingAsync" />: the keys typed before the stop do not join the keys typed once the
	/// tracking runs again.
	/// </summary>
	[Test]
	public async Task StopTrackingAsync_Forgets_The_Typed_Keys()
	{
		// Arrange
		FileDto dto = CreateFileDto(KeyCode.VcQ, KeyCode.VcA);

		IHotkeyContentCopier hotkeyContentCopier = Substitute.For<IHotkeyContentCopier>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(hotkeyContentCopier);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			// The clock stands still, so no pause breaks the input.
			builder
				.RegisterType<FakeTimeProvider>()
				.As<TimeProvider>();
		});

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>();

		sut.Hierarchy = [dto];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcQ);

		// Act
		await sut.StopTrackingAsync();

		// The tree comes back as a start of the tracking hands it over.
		sut.Hierarchy = [dto];

		await sut.HandleKeyReleasedAsync(EventMask.LeftCtrl, KeyCode.VcA);

		// Assert
		await hotkeyContentCopier
			.DidNotReceive()
			.CopyAsync(dto);
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StopTrackingAsync" />: a stop gives the lock back, so the next stop is not left waiting.
	/// </summary>
	[Test]
	public async Task StopTrackingAsync_Gives_The_Lock_Back()
	{
		// Arrange
		TestGlobalHook hook = new();

		using AutoMock mock = AutoMock.GetLoose();

		GlobalHookRunner runner = mock.Create<GlobalHookRunner>(TypedParameter.From<IGlobalHook>(hook));

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>(TypedParameter.From<IGlobalHookControl>(runner));

		await sut.StopTrackingAsync();

		// Act
		// A lock not given back leaves the second stop waiting forever.
		Func<Task> stopAgain = () => sut
			.StopTrackingAsync()
			.WithHangLimitAsync();

		// Assert
		await stopAgain
			.Should()
			.NotThrowAsync();
	}

	/// <summary>
	/// <see cref="KeyboardInputHook.StopTrackingAsync" />: the running hook is stopped and the tracked hierarchy is cleared.
	/// </summary>
	[Test]
	public async Task StopTrackingAsync_Stops_Hook()
	{
		// Arrange
		TestGlobalHook hook = new();

		using AutoMock mock = AutoMock.GetLoose();

		GlobalHookRunner runner = mock.Create<GlobalHookRunner>(TypedParameter.From<IGlobalHook>(hook));

		KeyboardInputHook sut = mock.Create<KeyboardInputHook>(TypedParameter.From<IGlobalHookControl>(runner));

		sut.Hierarchy = ItemDtoFactory.CreateFileDtos(5);

		await runner.StartAsync();

		sut.IsRunning
			.Should()
			.BeTrue();

		// Act
		await sut.StopTrackingAsync();

		// Assert
		sut.IsRunning
			.Should()
			.BeFalse();

		sut.Hierarchy
			.Should()
			.BeNull();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Creates a file whose hotkey is the keys pressed with the left Ctrl, in their order.
	/// </summary>
	private static FileDto CreateFileDto(params KeyCode[] hotkey)
	{
		FileDto dto = ItemDtoFactory.CreateFileDto();

		KeyStroke[] keyStrokes = [.. hotkey.Select(static x => new KeyStroke
		{
			Code = x,
			Mask = EventMask.LeftCtrl
		})];

		dto
			.Hotkeys
			.AddRange(HotkeyFactory.CreateHotkeyDtos(keyStrokes));

		return dto;
	}
	#endregion
}
