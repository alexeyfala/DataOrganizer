using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.Behaviors.Input;
using DataOrganizer.UI.UnitTests.TestHelpers;
using DataOrganizer.UI.UnitTests.TestHelpers.Factories;
using Microsoft.Extensions.Time.Testing;
using System;

namespace DataOrganizer.UI.UnitTests.Behaviors.Input;

/// <summary>
/// Tests of <see cref="ClosePopupOnPointerLeaveBehavior" /> type.
/// </summary>
[TestFixture]
internal sealed class ClosePopupOnPointerLeaveBehaviorTests
{
	#region Data
	/// <summary>
	/// A point over the content of the window and of an open popup alike.
	/// </summary>
	private static readonly Point Inside = new(5.0, 5.0);

	/// <summary>
	/// Time without the pointer after which the popup closes.
	/// </summary>
	private static readonly TimeSpan LeaveTime = TimeSpan.FromMilliseconds(500.0);

	/// <summary>
	/// A point beyond the edges of the window and of an open popup alike.
	/// </summary>
	private static readonly Point Outside = new(-10.0, -10.0);
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup closed and opened again while its closing waits starts afresh
	/// and stays open.
	/// </summary>
	[AvaloniaTest]
	public void Closing_Drops_The_Wait()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		Leave(popupRoot);

		// Act
		setup
			.Popup
			.Close();

		HeadlessWindow.OpenNativePopup(setup.Popup);

		time.Advance(LeaveTime);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup inside a pinned one that the pointer has left stays open
	/// while the window is active and closes once it is not, though only the outer popup hears of that.
	/// </summary>
	[AvaloniaTest]
	public void Deactivation_Closes_A_Nested_Popup_Left_Before()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		// The popup moves from the window into another popup.
		setup.Window.Content = null;

		Popup outer = PopupFactory.CreatePopup(setup.Popup);

		setup.Window.Content = outer;

		Dispatcher
			.UIThread
			.RunJobs();

		HeadlessWindow.OpenNativePopup(outer);

		PopupRoot nestedRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		Leave(nestedRoot);

		time.Advance(LeaveTime);

		// Act
		HeadlessWindow.Deactivate(setup.Window);

		bool isOpenBefore = setup
			.Popup
			.IsOpen;

		time.Advance(LeaveTime);

		// Assert
		isOpenBefore
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior.KeepOpen" />: the popup stays open without the pointer while it is set and
	/// closes once it is not.
	/// </summary>
	[AvaloniaTest]
	public void KeepOpen_Holds_The_Popup_While_It_Is_Set()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		setup.Behavior.KeepOpen = true;

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		Leave(popupRoot);

		// Act
		time.Advance(LeaveTime);

		bool isHeld = setup
			.Popup
			.IsOpen;

		setup.Behavior.KeepOpen = false;

		time.Advance(LeaveTime);

		// Assert
		isHeld
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: the pointer that leaves the window while the popup is closed does not
	/// close the popup opened after that.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_After_The_Closing_Starts_No_Wait()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		HeadlessWindow.Deactivate(setup.Window);

		HeadlessWindow.OpenNativePopup(setup.Popup);

		setup
			.Popup
			.Close();

		// Act
		Leave(setup.Window);

		HeadlessWindow.OpenNativePopup(setup.Popup);

		time.Advance(LeaveTime);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup that the pointer has left again waits the whole time from the
	/// last leave.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_Again_Counts_The_Time_Anew()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		Leave(popupRoot);

		time.Advance(LeaveTime * 0.75);

		// Act
		Leave(popupRoot);

		time.Advance(LeaveTime * 0.75);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: the popup of an inactive window closes half a second after the pointer
	/// has left the popup or the window, not earlier.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_Closes_The_Popup_Of_An_Inactive_Window([Values] bool isPopupLeft)
	{
		// Arrange
		FakeTimeProvider time = new();

		TimeSpan moment = TimeSpan.FromMilliseconds(1.0);

		Setup setup = CreateSetup(time);

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		// Act
		Leave(isPopupLeft ? popupRoot : setup.Window);

		time.Advance(LeaveTime - moment);

		bool isOpenBefore = setup
			.Popup
			.IsOpen;

		time.Advance(moment);

		// Assert
		isOpenBefore
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup that opens from another one stays open while the pointer rests
	/// on that other popup, and closes once the pointer has left both.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_For_The_Outer_Popup_Keeps_The_Nested_One_Open()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		// The popup moves from the window into another popup.
		setup.Window.Content = null;

		Popup outer = PopupFactory.CreatePopup(setup.Popup);

		setup.Window.Content = outer;

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot outerRoot = HeadlessWindow.OpenNativePopup(outer);

		PopupRoot nestedRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		// Act
		Leave(nestedRoot);

		outerRoot.MouseMove(Inside);

		time.Advance(LeaveTime);

		bool isOpenUnderOuter = setup
			.Popup
			.IsOpen;

		outerRoot.MouseMove(Outside);

		time.Advance(LeaveTime);

		// Assert
		isOpenUnderOuter
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup without the light dismiss, as a pinned one, stays open without
	/// the pointer.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_Keeps_The_Popup_Without_The_Light_Dismiss_Open()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		setup.Popup.IsLightDismissEnabled = false;

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		// Act
		Leave(popupRoot);

		time.Advance(LeaveTime);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a pointer that goes from the window to the popup keeps it open.
	/// </summary>
	[AvaloniaTest]
	public void Leaving_The_Window_For_The_Popup_Keeps_It_Open()
	{
		// Arrange
		FakeTimeProvider time = new();

		Setup setup = CreateSetup(time);

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		// Act
		Leave(setup.Window);

		popupRoot.MouseMove(Inside);

		time.Advance(LeaveTime);

		// Assert
		setup.Popup.IsOpen
			.Should()
			.BeTrue();
	}

	/// <summary>
	/// <see cref="ClosePopupOnPointerLeaveBehavior" />: a popup stays open without the pointer while another one opened from
	/// inside it is open, and closes after it.
	/// </summary>
	[AvaloniaTest]
	public void Nested_Popup_Holds_The_Outer_One_While_It_Is_Open()
	{
		// Arrange
		FakeTimeProvider time = new();

		Popup nested = PopupFactory.CreatePopup();

		Setup setup = CreateSetup(time, nested);

		HeadlessWindow.Deactivate(setup.Window);

		PopupRoot popupRoot = HeadlessWindow.OpenNativePopup(setup.Popup);

		HeadlessWindow.OpenNativePopup(nested);

		// Act
		Leave(popupRoot);

		time.Advance(LeaveTime);

		bool isHeld = setup
			.Popup
			.IsOpen;

		nested.Close();

		time.Advance(LeaveTime);

		// Assert
		isHeld
			.Should()
			.BeTrue();

		setup.Popup.IsOpen
			.Should()
			.BeFalse();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Builds a closed popup with the light dismiss around <paramref name="nested" /> in a shown window and attaches the
	/// behavior to it, timed by <paramref name="time" />.
	/// </summary>
	private static Setup CreateSetup(FakeTimeProvider time, Popup? nested = null)
	{
		Popup popup = PopupFactory.CreatePopup(nested);

		popup.IsLightDismissEnabled = true;

		ClosePopupOnPointerLeaveBehavior behavior = new()
		{
			RunTimer = time.Run
		};

		behavior.Attach(popup);

		return new()
		{
			Behavior = behavior,
			Popup = popup,
			Window = HeadlessWindow.Show(popup)
		};
	}

	/// <summary>
	/// Moves the mouse over the window or the popup, then beyond its edges.
	/// </summary>
	private static void Leave(TopLevel topLevel)
	{
		topLevel.MouseMove(Inside);

		topLevel.MouseMove(Outside);
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// A closed popup in a shown window with the behavior attached to it.
	/// </summary>
	private sealed record Setup
	{
		#region Properties
		/// <summary>
		/// Behavior attached to the popup.
		/// </summary>
		public required ClosePopupOnPointerLeaveBehavior Behavior { get; init; }

		/// <summary>
		/// Popup that carries the behavior.
		/// </summary>
		public required Popup Popup { get; init; }

		/// <summary>
		/// Shown window that holds the popup.
		/// </summary>
		public required Window Window { get; init; }
		#endregion
	}
	#endregion
}
