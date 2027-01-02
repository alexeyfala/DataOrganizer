using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using DataOrganizer.UI.Behaviors;
using DataOrganizer.UI.Interfaces;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Styles.Controls;
using NSubstitute;

namespace DataOrganizer.UI.UnitTests.Behaviors;

/// <summary>
/// Tests of <see cref="SnackbarHostBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class SnackbarHostBehaviorTests
{
	#region Data
	/// <summary>
	/// Name that the host needs to come into the tree.
	/// </summary>
	private const string HostName = "Host";
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="SnackbarHostBehavior" />: a host attached before it is shown is handed over once it has loaded.
	/// </summary>
	[AvaloniaTest]
	public void Loaded_Hands_The_Host_Over()
	{
		// Arrange
		ISnackbarPresenter presenter = Substitute.For<ISnackbarPresenter>();

		SnackbarHost host = new()
		{
			HostName = HostName
		};

		SnackbarHostBehavior sut = new()
		{
			Presenter = presenter
		};

		sut.Attach(host);

		// Act
		HeadlessWindow.Show(host);

		// Assert
		presenter
			.Received(1)
			.AttachHost(host);
	}

	/// <summary>
	/// <see cref="SnackbarHostBehavior" />: a host that leaves the screen is taken back from the presenter.
	/// </summary>
	[AvaloniaTest]
	public void Unloaded_Takes_The_Host_Back()
	{
		// Arrange
		ISnackbarPresenter presenter = Substitute.For<ISnackbarPresenter>();

		SnackbarHost host = new()
		{
			HostName = HostName
		};

		Window window = HeadlessWindow.Show(host);

		SnackbarHostBehavior sut = new()
		{
			Presenter = presenter
		};

		// Attached by hand, the behavior stays on the host and hears of its leaving from the event alone.
		sut.Attach(host);

		// Act
		window.Content = null;

		Dispatcher
			.UIThread
			.RunJobs();

		// Assert
		presenter
			.Received(1)
			.DetachHost(host);
	}
	#endregion
}
