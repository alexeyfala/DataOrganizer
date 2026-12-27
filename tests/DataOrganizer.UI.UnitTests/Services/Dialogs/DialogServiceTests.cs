using Autofac;
using Autofac.Extras.Moq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using CommunityToolkit.Mvvm.Messaging;
using DataOrganizer.Documents.Notes.Helpers;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Infrastructure.DialogContracts.Constants;
using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Infrastructure.DialogContracts.Interfaces;
using DataOrganizer.Infrastructure.Settings.Dto;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Infrastructure.Settings.Services;
using DataOrganizer.Infrastructure.UnitTests.Settings.TestHelpers.Factories;
using DataOrganizer.Security.Helpers;
using DataOrganizer.Shared.Helpers;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;
using DataOrganizer.SystemIntegration.GlobalHotkeys.Interfaces;
using DataOrganizer.TestSupport.Common;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Services.Dialogs;
using DataOrganizer.UI.Services.Views;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Fakes;
using DataOrganizer.UI.ViewModels.Dialogs;
using DataOrganizer.UI.ViewModels.Windows;
using DataOrganizer.UI.Views.Dialogs;
using DataOrganizer.UI.Views.Settings;
using DataOrganizer.UI.Windows;
using DataOrganizer.Workflows.AppLifecycle.Services;
using DialogHostAvalonia;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Services.Dialogs;

/// <summary>
/// Tests of <see cref="DialogService" /> type.
/// </summary>
[TestFixture]
internal sealed class DialogServiceTests
{
	#region Methods
	/// <summary>
	/// <see cref="DialogService.CapturePasswordAndScrub" />: when confirmed but the input is blank,
	/// returns an empty secret and clears the input.
	/// </summary>
	[AvaloniaTest]
	public void CapturePasswordAndScrub_When_Confirmed_But_Blank_Returns_Empty()
	{
		// Arrange
		// Non-interned blank: the finally branch wipes it in place, which would corrupt a literal.
		string typed = new(' ', 3);

		TextBox input = new() { Text = typed };

		// Act
		using PinnedSecret result = DialogService.CapturePasswordAndScrub(input, confirmed: true);

		// Assert
		result.IsEmpty
			.Should()
			.BeTrue();

		input.Text
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DialogService.CapturePasswordAndScrub" />: when confirmed with non-blank input,
	/// returns the typed characters, wipes the source string and clears the input.
	/// </summary>
	[AvaloniaTest]
	public void CapturePasswordAndScrub_When_Confirmed_Returns_Characters_And_Wipes_Source()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		TextBox input = new() { Text = typed };

		// Act
		using PinnedSecret result = DialogService.CapturePasswordAndScrub(input, confirmed: true);

		// Assert
		result
			.AsReadOnlySpan()
			.ToArray()
			.Should()
			.Equal('s', 'e', 'c', 'r', 'e', 't');

		input.Text
			.Should()
			.BeNull();

		typed
			.Should()
			.Be(new string('\0', typed.Length));
	}

	/// <summary>
	/// <see cref="DialogService.CapturePasswordAndScrub" />: the confirmation input is wiped and
	/// cleared as well, and only the password is handed out.
	/// </summary>
	[AvaloniaTest]
	public void CapturePasswordAndScrub_When_Confirmed_Wipes_The_Confirmation_Too()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		string repeated = new(['s', 'e', 'c', 'r', 'e', 't']);

		TextBox input = new()
		{
			Text = typed
		};

		TextBox confirmation = new()
		{
			Text = repeated
		};

		// Act
		using PinnedSecret result = DialogService.CapturePasswordAndScrub(input, confirmed: true, confirmation);

		// Assert
		result
			.AsReadOnlySpan()
			.ToArray()
			.Should()
			.Equal('s', 'e', 'c', 'r', 'e', 't');

		confirmation.Text
			.Should()
			.BeNull();

		repeated
			.Should()
			.Be(new string('\0', repeated.Length));
	}

	/// <summary>
	/// <see cref="DialogService.CapturePasswordAndScrub" />: on cancel, returns an empty secret,
	/// wipes the typed text in place and clears the input.
	/// </summary>
	[AvaloniaTest]
	public void CapturePasswordAndScrub_When_Not_Confirmed_Returns_Empty_And_Wipes_Input()
	{
		// Arrange
		// new string(...) builds a non-interned instance: wiping a literal would corrupt the intern pool.
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		TextBox input = new() { Text = typed };

		// Act
		using PinnedSecret result = DialogService.CapturePasswordAndScrub(input, confirmed: false);

		// Assert
		result.IsEmpty
			.Should()
			.BeTrue();

		input.Text
			.Should()
			.BeNull();

		typed
			.Should()
			.Be(new string('\0', typed.Length));
	}

	/// <summary>
	/// <see cref="DialogService.CapturePasswordAndScrub" />: on cancel the confirmation input is
	/// wiped and cleared as well.
	/// </summary>
	[AvaloniaTest]
	public void CapturePasswordAndScrub_When_Not_Confirmed_Wipes_The_Confirmation_Too()
	{
		// Arrange
		string typed = new(['s', 'e', 'c', 'r', 'e', 't']);

		string repeated = new(['s', 'e', 'c', 'r', 'e', 't']);

		TextBox input = new()
		{
			Text = typed
		};

		TextBox confirmation = new()
		{
			Text = repeated
		};

		// Act
		using PinnedSecret result = DialogService.CapturePasswordAndScrub(input, confirmed: false, confirmation);

		// Assert
		result.IsEmpty
			.Should()
			.BeTrue();

		confirmation.Text
			.Should()
			.BeNull();

		repeated
			.Should()
			.Be(new string('\0', repeated.Length));
	}

	/// <summary>
	/// <see cref="DialogService.EditHotkeysAsync" />: the header of the editor ends with the name of the file, in quotes.
	/// </summary>
	[AvaloniaTest]
	public async Task EditHotkeysAsync_Heads_The_Editor_With_The_Name()
	{
		// Arrange
		const string name = "file.txt";

		using AutoMock viewModelMock = AutoMock.GetLoose();

		HotkeysEditorViewModel viewModel = viewModelMock.Create<HotkeysEditorViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<HotkeysEditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<HotkeysEditorView>(Arg.Any<object[]>())
				.Returns(new HotkeysEditorView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<EditingHotkeysResult> task = sut.EditHotkeysAsync(name, []);

		Dispatcher
			.UIThread
			.RunJobs();

		string? header = viewModel.Header;

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		DialogHost.Close(DialogHostIdentifiers.Main);

		Dispatcher
			.UIThread
			.RunJobs();

		await task;

		window.Close();

		// Assert
		header
			.Should()
			.EndWith(QuoteBuilder.Build(name));
	}

	/// <summary>
	/// <see cref="DialogService.EditHotkeysAsync" />: a call that comes while the main host shows a dialog saves nothing and
	/// stops the global hook that its editor started.
	/// </summary>
	[AvaloniaTest]
	public async Task EditHotkeysAsync_Saves_Nothing_Over_An_Open_Dialog()
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		IGlobalHookRunner hookRunner = Substitute.For<IGlobalHookRunner>();

		using AutoMock viewModelMock = AutoMock.GetLoose(builder => builder.RegisterInstance(hookRunner));

		HotkeysEditorViewModel viewModel = viewModelMock.Create<HotkeysEditorViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<HotkeysEditorViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<HotkeysEditorView>(Arg.Any<object[]>())
				.Returns(new HotkeysEditorView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(new TextBlock(), host);

		// Act
		Task<EditingHotkeysResult> task = sut.EditHotkeysAsync("file.txt", []);

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		EditingHotkeysResult result = await task.WithHangLimitAsync();

		result.IsSaved
			.Should()
			.BeFalse();

		await hookRunner
			.Received(1)
			.StopAsync();
	}

	/// <summary>
	/// <see cref="DialogService.PickAppAsync" />: the auto-lock closes the choice of a program for a sensitive file and
	/// leaves any other one.
	/// </summary>
	[AvaloniaTest]
	public void PickAppAsync_Lets_The_Auto_Lock_Close_Only_A_Sensitive_Choice([Values] bool isSensitive)
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose();

		AppPickerViewModel viewModel = viewModelMock.Create<AppPickerViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<AppPickerViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<AppPickerView>(Arg.Any<object[]>())
				.Returns(new AppPickerView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = HeadlessWindow.Show(host);

		_ = sut.PickAppAsync([], isSensitive);

		// Act
		mock
			.Create<IDialogCloser>()
			.CloseSensitive(DialogHostIdentifiers.Main);

		bool isOpen = host.IsOpen;

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		isOpen
			.Should()
			.Be(!isSensitive);
	}

	/// <summary>
	/// <see cref="DialogService.RequestKeyValueInputAsync" />: the auto-lock closes the input of a sensitive text and leaves
	/// any other one.
	/// </summary>
	[AvaloniaTest]
	public void RequestKeyValueInputAsync_Lets_The_Auto_Lock_Close_Only_A_Sensitive_Input([Values] bool isSensitive)
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = viewModelMock.Create<KeyValueInputViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<KeyValueInputViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<KeyValueInputView>(Arg.Any<object[]>())
				.Returns(new KeyValueInputView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = HeadlessWindow.Show(host);

		_ = sut.RequestKeyValueInputAsync(new()
		{
			DefaultButtonText = "Save",
			Header = "Header",
			IsSensitive = isSensitive
		});

		// Act
		mock
			.Create<IDialogCloser>()
			.CloseSensitive(DialogHostIdentifiers.Main);

		bool isOpen = host.IsOpen;

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		isOpen
			.Should()
			.Be(!isSensitive);
	}

	/// <summary>
	/// <see cref="DialogService.RequestKeyValueInputAsync" />: the dialog opens in the host named by the parameters, while
	/// the main window has a host of its own.
	/// </summary>
	[AvaloniaTest]
	public void RequestKeyValueInputAsync_Shows_The_Dialog_In_The_Named_Host()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = viewModelMock.Create<KeyValueInputViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<KeyValueInputViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<KeyValueInputView>(Arg.Any<object[]>())
				.Returns(new KeyValueInputView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost mainHost = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		DialogHost notepadHost = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		Window mainWindow = new()
		{
			Content = mainHost
		};

		Window notepadWindow = new()
		{
			Content = notepadHost
		};

		mainWindow.Show();

		notepadWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = sut.RequestKeyValueInputAsync(new()
		{
			DefaultButtonText = "Rename",
			DialogHostIdentifier = DialogHostIdentifiers.Notepad,
			Header = "Rename"
		});

		Dispatcher
			.UIThread
			.RunJobs();

		bool isNotepadHostOpen = notepadHost.IsOpen;

		bool isMainHostOpen = mainHost.IsOpen;

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		mainWindow.Close();

		notepadWindow.Close();

		// Assert
		isNotepadHostOpen
			.Should()
			.BeTrue();

		isMainHostOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogService.RequestKeyValueInputAsync" />: the input tells whether it was confirmed the second way the
	/// dialog offers.
	/// </summary>
	[AvaloniaTest]
	public async Task RequestKeyValueInputAsync_Tells_The_Way_The_Input_Is_Confirmed([Values] bool isSecondary)
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		KeyValueInputViewModel viewModel = viewModelMock.Create<KeyValueInputViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<KeyValueInputViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<KeyValueInputView>(Arg.Any<object[]>())
				.Returns(new KeyValueInputView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Task<KeyValueInput?> task = sut.RequestKeyValueInputAsync(new()
		{
			DefaultButtonText = "Add",
			Header = "Add",
			Key = "Name",
			SecondaryConfirmText = "Add and show"
		});

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		await (isSecondary ? viewModel.ConfirmSecondaryCommand : viewModel.ConfirmCommand).ExecuteAsync(null);

		KeyValueInput? input = await task;

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		DialogHost.Close(DialogHostIdentifiers.Main);

		Dispatcher
			.UIThread
			.RunJobs();

		window.Close();

		// Assert
		input
			.Should()
			.Be(new KeyValueInput
			{
				IsSecondaryConfirmed = isSecondary,
				Key = "Name"
			});
	}

	/// <summary>
	/// <see cref="DialogService.RequestMultilineTextAsync" />: the header of the dialog carries the given name,
	/// a blank name leaves the label alone.
	/// </summary>
	[AvaloniaTest]
	public async Task RequestMultilineTextAsync_Heads_The_Dialog([Values(null, "", "   ", "Name")] string? name)
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		MultilineTextEditViewModel viewModel = viewModelMock.Create<MultilineTextEditViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<MultilineTextEditViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<MultilineTextEditView>(Arg.Any<object[]>())
				.Returns(new MultilineTextEditView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new() { Content = host };

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<TextInputResult> task = sut.RequestMultilineTextAsync("text", name);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		viewModel.Header
			.Should()
			.Be(NoteHeaderBuilder.Build(name));

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		await viewModel
			.CancelCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		await task;

		window.Close();
	}

	/// <summary>
	/// <see cref="DialogService.RequestMultilineTextAsync" />: the auto-lock closes the input of a sensitive text and leaves
	/// any other one.
	/// </summary>
	[AvaloniaTest]
	public void RequestMultilineTextAsync_Lets_The_Auto_Lock_Close_Only_A_Sensitive_Text([Values] bool isSensitive)
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose();

		MultilineTextEditViewModel viewModel = viewModelMock.Create<MultilineTextEditViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<MultilineTextEditViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<MultilineTextEditView>(Arg.Any<object[]>())
				.Returns(new MultilineTextEditView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = HeadlessWindow.Show(host);

		_ = sut.RequestMultilineTextAsync("text", isSensitive: isSensitive);

		// Act
		mock
			.Create<IDialogCloser>()
			.CloseSensitive(DialogHostIdentifiers.Main);

		bool isOpen = host.IsOpen;

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		isOpen
			.Should()
			.Be(!isSensitive);
	}

	/// <summary>
	/// <see cref="DialogService.RequestPasswordAsync" />: a request that comes while the main host shows a dialog gets no
	/// password, and nothing fails on the way.
	/// </summary>
	[AvaloniaTest]
	public async Task RequestPasswordAsync_Gives_No_Password_Over_An_Open_Dialog()
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		List<Task> watched = [];

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			// The host refuses a second dialog with a failed task.
			exceptionHandler.Watch(Arg.Do<Task>(watched.Add));

			builder.RegisterInstance(exceptionHandler);
		});

		PasswordBoxViewModel viewModel = viewModelMock.Create<PasswordBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<PasswordBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<PasswordBoxView>(Arg.Any<object[]>())
				.Returns(new PasswordBoxView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(new TextBlock(), host);

		// Act
		Task<PinnedSecret> task = sut.RequestPasswordAsync("header");

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		using PinnedSecret password = await task.WithHangLimitAsync();

		password.IsEmpty
			.Should()
			.BeTrue();

		watched
			.Should()
			.OnlyContain(static x => x.IsCompletedSuccessfully);
	}

	/// <summary>
	/// <see cref="DialogService.RequestPasswordAsync" />: the dialog is left to the UI thread; nothing of it is built on the
	/// calling one.
	/// </summary>
	[Test]
	public async Task RequestPasswordAsync_Leaves_The_Dialog_To_The_UI_Thread()
	{
		// Arrange
		IDispatcherAccessor dispatcher = Substitute.For<IDispatcherAccessor>();

		IViewFactory viewFactory = Substitute.For<IViewFactory>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			builder.RegisterInstance(dispatcher);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		// Act
		_ = sut.RequestPasswordAsync("header");

		// Assert
		await dispatcher
			.Received(1)
			.PostAsync(Arg.Any<Func<Task<PinnedSecret>>>());

		viewFactory
			.DidNotReceive()
			.CreateViewModel<PasswordBoxViewModel>();
	}

	/// <summary>
	/// <see cref="DialogService.RequestPasswordAsync" />: the auto-lock closes the input of a password.
	/// </summary>
	[AvaloniaTest]
	public void RequestPasswordAsync_Lets_The_Auto_Lock_Close_The_Dialog()
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose();

		PasswordBoxViewModel viewModel = viewModelMock.Create<PasswordBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<PasswordBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<PasswordBoxView>(Arg.Any<object[]>())
				.Returns(new PasswordBoxView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder
				.RegisterType<InlineDispatcherAccessor>()
				.As<IDispatcherAccessor>();

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = HeadlessWindow.Show(host);

		_ = sut.RequestPasswordAsync("header");

		// Act
		mock
			.Create<IDialogCloser>()
			.CloseSensitive(DialogHostIdentifiers.Main);

		bool isOpen = host.IsOpen;

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		isOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesCancelAsync" /> and <see cref="DialogService.RequestYesNoAsync" />: each question
	/// shows its own second button, «Cancel» or «No».
	/// </summary>
	[AvaloniaTest]
	public void RequestYesCancelAsync_Shows_Cancel_Where_RequestYesNoAsync_Shows_No([Values] bool isYesCancel)
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = new()
		{
			Content = new DialogHost
			{
				Identifier = DialogHostIdentifiers.Main
			}
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = isYesCancel
			? sut.RequestYesCancelAsync("Text")
			: sut.RequestYesNoAsync("Text");

		Dispatcher
			.UIThread
			.RunJobs();

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		viewModel.IsCancelButtonVisible
			.Should()
			.Be(isYesCancel);

		viewModel.IsNoButtonVisible
			.Should()
			.Be(!isYesCancel);
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: a question that comes while its host shows a dialog is answered «No»,
	/// and nothing fails on the way.
	/// </summary>
	[AvaloniaTest]
	public async Task RequestYesNoAsync_Answers_No_Over_An_Open_Dialog()
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		List<Task> watched = [];

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			ITaskExceptionHandler exceptionHandler = Substitute.For<ITaskExceptionHandler>();

			// The host refuses a second dialog with a failed task.
			exceptionHandler.Watch(Arg.Do<Task>(watched.Add));

			builder.RegisterInstance(exceptionHandler);
		});

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Notepad)
				.Returns(host);

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(new TextBlock(), host);

		// Act
		Task<bool> task = sut.RequestYesNoAsync("Text", DialogHostIdentifiers.Notepad);

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		bool answer = await task.WithHangLimitAsync();

		answer
			.Should()
			.BeFalse();

		watched
			.Should()
			.OnlyContain(static x => x.IsCompletedSuccessfully);
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: an answer closes the dialog in the host it was asked in.
	/// </summary>
	[AvaloniaTest]
	public void RequestYesNoAsync_Closes_The_Named_Host_On_An_Answer()
	{
		// Arrange
		DialogHost notepadHost = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		Window notepadWindow = new()
		{
			Content = notepadHost
		};

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			// The dialog looks for its host among the windows of the application, which the headless one does not list.
			IClassicDesktopStyleApplicationLifetime lifetime = Substitute.For<IClassicDesktopStyleApplicationLifetime>();

			Application app = Substitute.For<Application>();

			lifetime
				.Windows
				.Returns([notepadWindow]);

			app.ApplicationLifetime = lifetime;

			builder.RegisterInstance(app);

			builder
				.RegisterType<DesktopAccessor>()
				.As<IDialogHostFinder>();

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();
		});

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		notepadWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = sut.RequestYesNoAsync("Text", DialogHostIdentifiers.Notepad);

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		viewModel
			.YesButtonPressedCommand
			.Execute(null);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isNotepadHostOpen = notepadHost.IsOpen;

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		notepadWindow.Close();

		// Assert
		isNotepadHostOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: the auto-lock closes a sensitive question and leaves any other one.
	/// </summary>
	[AvaloniaTest]
	public void RequestYesNoAsync_Lets_The_Auto_Lock_Close_Only_A_Sensitive_Question([Values] bool isSensitive)
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = HeadlessWindow.Show(host);

		_ = sut.RequestYesNoAsync("Text", isSensitive: isSensitive);

		// Act
		mock
			.Create<IDialogCloser>()
			.CloseSensitive(DialogHostIdentifiers.Main);

		bool isOpen = host.IsOpen;

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		isOpen
			.Should()
			.Be(!isSensitive);
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: the closed popup of the favorites window, which holds its host, opens
	/// for a dialog of that window and stays closed for a dialog of another one.
	/// </summary>
	[AvaloniaTest]
	public void RequestYesNoAsync_Opens_The_Popup_Of_The_Favorites_For_Its_Dialog([Values] bool isAskedInFavorites)
	{
		// Arrange
		using AutoMock boxMock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel box = boxMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(box);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(box));

			// The favorites of the popup.
			builder
				.RegisterType<ScopeViewFactory>()
				.As<IViewModelFactory>();

			builder
				.RegisterType<StrongReferenceMessenger>()
				.As<IMessenger>()
				.SingleInstance();

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterType<WorkSession>()
				.AsImplementedInterfaces()
				.SingleInstance();
		});

		FavoritesViewModel viewModel = mock.Create<FavoritesViewModel>();

		FavoritesWindow favoritesWindow = new(viewModel);

		DialogHost notepadHost = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		Window notepadWindow = new()
		{
			Content = notepadHost
		};

		DialogService sut = mock.Create<DialogService>();

		favoritesWindow.Show();

		notepadWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = sut.RequestYesNoAsync("Text", isAskedInFavorites ? DialogHostIdentifiers.Main : DialogHostIdentifiers.Notepad);

		bool isFavoritesHostOpen = favoritesWindow.MainDialogHost.IsOpen;

		bool isNotepadHostOpen = notepadHost.IsOpen;

		bool isPopupOpen = viewModel.IsPopupOpen;

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		favoritesWindow.Close();

		notepadWindow.Close();

		// Assert
		isFavoritesHostOpen
			.Should()
			.Be(isAskedInFavorites);

		isNotepadHostOpen
			.Should()
			.Be(!isAskedInFavorites);

		isPopupOpen
			.Should()
			.Be(isAskedInFavorites);
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: a dialog of the main window opens in its host while another window
	/// has a host of its own.
	/// </summary>
	[AvaloniaTest]
	public void RequestYesNoAsync_Shows_The_Dialog_In_The_Main_Host_Beside_Another_One()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost mainHost = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		DialogHost notepadHost = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		Window mainWindow = new()
		{
			Content = mainHost
		};

		Window notepadWindow = new()
		{
			Content = notepadHost
		};

		mainWindow.Show();

		notepadWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = sut.RequestYesNoAsync("Text");

		Dispatcher
			.UIThread
			.RunJobs();

		bool isMainHostOpen = mainHost.IsOpen;

		bool isNotepadHostOpen = notepadHost.IsOpen;

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		mainWindow.Close();

		notepadWindow.Close();

		// Assert
		isMainHostOpen
			.Should()
			.BeTrue();

		isNotepadHostOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogService.RequestYesNoAsync" />: the dialog opens in the named host, while the main window has a host
	/// of its own.
	/// </summary>
	[AvaloniaTest]
	public void RequestYesNoAsync_Shows_The_Dialog_In_The_Named_Host()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		YesNoCancelBoxViewModel viewModel = viewModelMock.Create<YesNoCancelBoxViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<YesNoCancelBoxViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<YesNoCancelBoxView>(Arg.Any<object[]>())
				.Returns(new YesNoCancelBoxView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost mainHost = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		DialogHost notepadHost = new()
		{
			Identifier = DialogHostIdentifiers.Notepad
		};

		Window mainWindow = new()
		{
			Content = mainHost
		};

		Window notepadWindow = new()
		{
			Content = notepadHost
		};

		mainWindow.Show();

		notepadWindow.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		_ = sut.RequestYesNoAsync("Text", DialogHostIdentifiers.Notepad);

		Dispatcher
			.UIThread
			.RunJobs();

		bool isNotepadHostOpen = notepadHost.IsOpen;

		bool isMainHostOpen = mainHost.IsOpen;

		// Closed before the assertions: a closed window takes its host out of the list every headless test shares.
		mainWindow.Close();

		notepadWindow.Close();

		// Assert
		isNotepadHostOpen
			.Should()
			.BeTrue();

		isMainHostOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="DialogService.ShowEntityCreationAsync" />: the header of the dialog ends with the name of the folder the
	/// object goes to, in quotes.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowEntityCreationAsync_Heads_The_Dialog_With_The_Folder()
	{
		// Arrange
		const string folderName = "Documents";

		using AutoMock viewModelMock = AutoMock.GetLoose();

		EntityCreationViewModel viewModel = viewModelMock.Create<EntityCreationViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EntityCreationViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<EntityCreationView>(Arg.Any<object[]>())
				.Returns(new EntityCreationView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new() { Content = host };

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<EntityCreationResult?> task = sut.ShowEntityCreationAsync(folderName);

		Dispatcher
			.UIThread
			.RunJobs();

		string? header = viewModel.Header;

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		await viewModel
			.CancelCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		await task;

		window.Close();

		// Assert
		header
			.Should()
			.EndWith(QuoteBuilder.Build(folderName));
	}

	/// <summary>
	/// <see cref="DialogService.ShowEntityCreationAsync" />: without a folder the dialog is headed by the main list, a
	/// header that names no folder.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowEntityCreationAsync_Heads_The_Dialog_With_The_Main_List_Without_A_Folder()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose();

		EntityCreationViewModel viewModel = viewModelMock.Create<EntityCreationViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<EntityCreationViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<EntityCreationView>(Arg.Any<object[]>())
				.Returns(new EntityCreationView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new() { Content = host };

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task<EntityCreationResult?> task = sut.ShowEntityCreationAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		string? header = viewModel.Header;

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		await viewModel
			.CancelCommand
			.ExecuteAsync(null);

		Dispatcher
			.UIThread
			.RunJobs();

		await task;

		window.Close();

		// Assert
		header
			.Should()
			.NotBeNullOrWhiteSpace()
			.And
			.NotContain(@"""");
	}

	/// <summary>
	/// <see cref="DialogService.ShowPropertiesAsync" />: the header of the dialog ends with the name of the object, in quotes.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowPropertiesAsync_Heads_The_Dialog_With_The_Name()
	{
		// Arrange
		const string name = "Documents";

		using AutoMock viewModelMock = AutoMock.GetLoose();

		PropertiesViewModel viewModel = viewModelMock.Create<PropertiesViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<PropertiesViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<PropertiesView>(Arg.Any<object[]>())
				.Returns(new PropertiesView(viewModel));

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		// Act
		Task task = sut.ShowPropertiesAsync(name, []);

		Dispatcher
			.UIThread
			.RunJobs();

		string header = viewModel.Header;

		// The dialog and the window are closed here, otherwise the host leaks into the following tests.
		DialogHost.Close(DialogHostIdentifiers.Main);

		Dispatcher
			.UIThread
			.RunJobs();

		await task;

		window.Close();

		// Assert
		header
			.Should()
			.EndWith(QuoteBuilder.Build(name));
	}

	/// <summary>
	/// <see cref="DialogService.ShowSettingsAsync" />: closing the view with unsaved changes keeps it
	/// open and asks for a confirmation, and discarding then closes it without saving.
	/// </summary>
	[AvaloniaTest]
	public async Task ShowSettingsAsync_Confirms_Closing_With_Unsaved_Changes()
	{
		// Arrange
		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			// The view model and the dialog service share one settings session, as they do in the application.
			builder
				.RegisterType<SettingsSession>()
				.AsSelf()
				.As<ISettingsDraft>()
				.SingleInstance();
		});

		SettingsViewModel viewModel = viewModelMock.Create<SettingsViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			viewFactory
				.CreateViewModel<SettingsViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<SettingsView>(Arg.Any<object[]>())
				.Returns(new SettingsView(viewModel));

			builder.RegisterInstance(viewFactory);

			builder
				.RegisterInstance(viewModelMock.Create<SettingsSession>())
				.As<ISettingsCloseGuard>();
		});

		DialogService sut = mock.Create<DialogService>();

		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		Window window = new() { Content = host };

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		Task showTask = sut.ShowSettingsAsync();

		Dispatcher
			.UIThread
			.RunJobs();

		viewModel.CheckForUpdates = !viewModel.CheckForUpdates;

		// Act
		DialogHost.Close(DialogHostIdentifiers.Main);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		showTask.IsCompleted
			.Should()
			.BeFalse();

		viewModel.IsConfirmingClose
			.Should()
			.BeTrue();

		// Act
		viewModel
			.DiscardAndCloseCommand
			.Execute(null);

		// The view model closes through a substituted IDialogHostCloser, so the real host is closed here.
		DialogHost.Close(DialogHostIdentifiers.Main);

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		await showTask;

		// Closed before the assertion, otherwise the host leaks into the following tests.
		window.Close();

		AppSettings? saved = await viewModelMock
			.Create<SettingsSession>()
			.EndAsync();

		saved
			.Should()
			.BeNull();
	}

	/// <summary>
	/// <see cref="DialogService.ShowSettingsAsync" />: a call that comes while the main host shows a dialog ends at once.
	/// </summary>
	[AvaloniaTest]
	public void ShowSettingsAsync_Ends_At_Once_Over_An_Open_Dialog()
	{
		// Arrange
		DialogHost host = new()
		{
			Identifier = DialogHostIdentifiers.Main
		};

		using AutoMock viewModelMock = AutoMock.GetLoose(builder =>
		{
			IAppSettingsWriter settingsStore = Substitute.For<IAppSettingsWriter>();

			settingsStore
				.Settings
				.Returns(SettingsFactory.CreateSettings());

			builder.RegisterInstance(settingsStore);

			builder
				.RegisterType<SettingsSession>()
				.As<ISettingsDraft>();
		});

		SettingsViewModel viewModel = viewModelMock.Create<SettingsViewModel>();

		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			IDialogHostFinder dialogHostFinder = Substitute.For<IDialogHostFinder>();

			IViewFactory viewFactory = Substitute.For<IViewFactory>();

			dialogHostFinder
				.FindDialogHost(DialogHostIdentifiers.Main)
				.Returns(host);

			viewFactory
				.CreateViewModel<SettingsViewModel>()
				.Returns(viewModel);

			viewFactory
				.CreateUserControl<SettingsView>(Arg.Any<object[]>())
				.Returns(new SettingsView(viewModel));

			builder
				.RegisterType<DialogCloser>()
				.As<IDialogCloser>();

			builder.RegisterInstance(dialogHostFinder);

			builder.RegisterInstance(viewFactory);
		});

		DialogService sut = mock.Create<DialogService>();

		Window window = new()
		{
			Content = host
		};

		window.Show();

		Dispatcher
			.UIThread
			.RunJobs();

		_ = DialogHost.Show(new TextBlock(), host);

		// Act
		Task task = sut.ShowSettingsAsync();

		// Closed before the assertion: a closed window takes its host out of the list every headless test shares.
		window.Close();

		// Assert
		task.IsCompletedSuccessfully
			.Should()
			.BeTrue();
	}
	#endregion
}
