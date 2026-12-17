using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Marks <see cref="InputElement.ContextRequestedEvent" /> as handled so it does not bubble to an outer control.
/// </summary>
internal sealed class SuppressContextRequestBubblingBehavior : Behavior<Interactive>
{
	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.ContextRequestedEvent" /> handler of <see cref="Behavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_ContextRequested(object? sender, ContextRequestedEventArgs e)
	{
		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.AddHandler(InputElement.ContextRequestedEvent, AssociatedObject_ContextRequested);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		AssociatedObject?.RemoveHandler(InputElement.ContextRequestedEvent, AssociatedObject_ContextRequested);
	}
	#endregion
}
