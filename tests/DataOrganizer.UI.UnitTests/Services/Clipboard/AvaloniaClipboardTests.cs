using Autofac;
using Autofac.Extras.Moq;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.Shared.Threading.Interfaces;
using DataOrganizer.UI.Interfaces.Views;
using DataOrganizer.UI.Services.Clipboard;
using DataOrganizer.UI.Services.Views;
using NSubstitute;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Services.Clipboard;

/// <summary>
/// Tests of <see cref="AvaloniaClipboard" /> type.
/// </summary>
[TestFixture]
internal sealed class AvaloniaClipboardTests
{
	#region Methods
	/// <summary>
	/// <see cref="AvaloniaClipboard.TryGetTextAsync" />: once no window is open, the clipboard of the last window found is
	/// read, as the clear on exit runs after the last window has closed.
	/// </summary>
	[AvaloniaTest]
	public async Task TryGetTextAsync_Reads_The_Clipboard_Once_No_Window_Is_Open()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose(builder =>
		{
			Window window = new();

			IWindowFinder windowFinder = Substitute.For<IWindowFinder>();

			// A window is open at the write, none at the read.
			windowFinder
				.FindWindow<Window>()
				.Returns(window, (Window?)null);

			builder.RegisterInstance(windowFinder);

			builder.RegisterInstance<IDispatcher>(Dispatcher.UIThread);

			builder
				.RegisterType<DispatcherAccessor>()
				.As<IDispatcherAccessor>();
		});

		AvaloniaClipboard sut = mock.Create<AvaloniaClipboard>();

		DataTransferItem item = new();

		item.SetText("a");

		DataTransfer transfer = new();

		transfer.Add(item);

		await sut.SetDataAsync(transfer);

		// Act
		string? result = await sut.TryGetTextAsync();

		// Assert
		result
			.Should()
			.Be("a");
	}
	#endregion
}
