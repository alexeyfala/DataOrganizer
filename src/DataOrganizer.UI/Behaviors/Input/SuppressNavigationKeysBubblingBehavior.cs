using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Keeps the keys that move over the rows of a list or a tree, expand or collapse them from bubbling to an outer control.
/// </summary>
internal sealed class SuppressNavigationKeysBubblingBehavior : Behavior<Interactive>
{
	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_KeyDown(object? sender, KeyEventArgs e)
	{
		if (!IsRowKey(e.Key))
		{
			return;
		}

		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.AddHandler(InputElement.KeyDownEvent, AssociatedObject_KeyDown);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		AssociatedObject?.RemoveHandler(InputElement.KeyDownEvent, AssociatedObject_KeyDown);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns <c>true</c> for a key that a list or a tree takes for its rows.
	/// </summary>
	private static bool IsRowKey(Key key)
	{
		return key is Key.Enter or Key.Add or Key.Subtract or Key.Multiply or Key.Divide
			|| key.ToNavigationDirection()?.IsDirectional() == true;
	}
	#endregion
}
