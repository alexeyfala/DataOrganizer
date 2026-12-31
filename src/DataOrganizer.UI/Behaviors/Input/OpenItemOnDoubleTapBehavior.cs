using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;
using DataOrganizer.UI.Helpers.Views;
using System.Windows.Input;

namespace DataOrganizer.UI.Behaviors.Input;

/// <summary>
/// Runs <see cref="Command" /> with the item of the associated list that a double click falls on; one on a button or a link
/// inside the item belongs to it alone.
/// </summary>
internal sealed class OpenItemOnDoubleTapBehavior : StyledElementBehavior<ListBox>
{
	#region Properties
	/// <summary>
	/// Command that opens an item; its parameter is the item.
	/// </summary>
	public ICommand? Command
	{
		get => GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Command" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> CommandProperty = AvaloniaProperty
		.Register<OpenItemOnDoubleTapBehavior, ICommand?>(name: nameof(Command));
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.DoubleTappedEvent" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_DoubleTapped(object? sender, TappedEventArgs e)
	{
		if (AssociatedObject is not { } list
			|| e.Source is not Visual source
			|| !InputSourceHelper.IsFromVisualSubtree(list, source)
			|| InputSourceHelper.IsOnButton(list, source)
			|| source.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { } container)
		{
			return;
		}

		Command?.Execute(list.ItemFromContainer(container));
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttached()
	{
		base.OnAttached();

		AssociatedObject?.AddHandler(InputElement.DoubleTappedEvent, AssociatedObject_DoubleTapped);
	}

	/// <inheritdoc />
	protected override void OnDetaching()
	{
		base.OnDetaching();

		AssociatedObject?.RemoveHandler(InputElement.DoubleTappedEvent, AssociatedObject_DoubleTapped);
	}
	#endregion
}
