using Avalonia;
using Avalonia.Layout;
using Avalonia.Xaml.Interactivity;
using Material.Styles.Controls;
using System;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

// Nuget: Material.Avalonia

/// <summary>
/// Gives the left drawer of a navigation drawer the width its content wants each time it opens, so that the widest
/// visible item sets it.
/// </summary>
internal sealed class DrawerWidthByItemsBehavior : Behavior<NavigationDrawer>
{
	#region Data
	/// <summary>
	/// Subscription to the opening of the left drawer.
	/// </summary>
	private IDisposable? _subscription;
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		_subscription = AssociatedObject?
			.GetObservable(NavigationDrawer.LeftDrawerOpenedProperty)
			.Where(static x => x)
			.Subscribe(_ => FitWidth());
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		_subscription?.Dispose();

		base.OnDetaching();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Sets the width of the left drawer to the width its content wants with nothing to limit it; measured on opening,
	/// as items may build their content only once loaded.
	/// </summary>
	private void FitWidth()
	{
		if (AssociatedObject?.LeftDrawerContent is not Layoutable content)
		{
			return;
		}

		content.Measure(Size.Infinity);

		AssociatedObject.LeftDrawerWidth = content.DesiredSize.Width;
	}
	#endregion
}
