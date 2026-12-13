using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Xaml.Interactivity;
using System;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Turns off the transitions of the attached control while it takes another data context, so that a reused view shows
/// its new item at once instead of animating to it.
/// </summary>
internal sealed class RebindWithoutTransitionsBehavior : Behavior<Control>
{
	#region Data
	/// <summary>
	/// Class of an element whose transitions the themes of Material, and the app's styles that follow them, leave out.
	/// </summary>
	private const string NoTransitionsClass = "no-transitions";
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="StyledElement.DataContextChanged" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DataContextChanged(object? sender, EventArgs e)
	{
		if (AssociatedObject is not { } control)
		{
			return;
		}

		// The class goes on the control alone: Material's TransitionAssist.DisableTransitions is inherited and would put it
		// on every element of the view, and take it off again, restyling them all twice.
		control.Classes.Set(NoTransitionsClass, true);

		// Posted, so that the transitions come back once the bindings and the layout have taken the new data context.
		Dispatcher
			.UIThread
			.Post(() => control.Classes.Set(NoTransitionsClass, false), DispatcherPriority.Background);
	}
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
