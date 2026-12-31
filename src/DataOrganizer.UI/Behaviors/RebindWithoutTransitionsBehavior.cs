using Avalonia;
using Avalonia.Controls;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Extensions.Views;
using System;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Turns off the transitions of the attached control while it takes another data context, so that a reused view shows
/// its new item at once instead of animating to it.
/// </summary>
internal sealed class RebindWithoutTransitionsBehavior : Behavior<Control>
{
	#region Event Handlers
	/// <summary>
	/// <see cref="StyledElement.DataContextChanged" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DataContextChanged(object? sender, EventArgs e) => AssociatedObject?.SkipTransitions();
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.DataContextChanged += AssociatedObject_DataContextChanged;
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		AssociatedObject?.DataContextChanged -= AssociatedObject_DataContextChanged;
	}
	#endregion
}
