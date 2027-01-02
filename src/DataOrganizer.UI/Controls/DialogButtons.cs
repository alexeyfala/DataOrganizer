using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;
using System.Reactive.Disposables;
using System.Windows.Input;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// The buttons at the bottom of a dialog: the main one, which Enter presses, and the one that cancels, which Esc presses;
/// with <see cref="SecondaryText" /> the main one has a list with a second way to confirm.
/// </summary>
[PseudoClasses(SecondaryPseudoClass)]
internal sealed class DialogButtons : TemplatedControl
{
	#region Properties
	/// <summary>
	/// Command of the button that cancels the dialog.
	/// </summary>
	public ICommand? CancelCommand
	{
		get => GetValue(CancelCommandProperty);
		set => SetValue(CancelCommandProperty, value);
	}

	/// <summary>
	/// Command of the main button.
	/// </summary>
	public ICommand? Command
	{
		get => GetValue(CommandProperty);
		set => SetValue(CommandProperty, value);
	}

	/// <summary>
	/// Command of the second way to confirm.
	/// </summary>
	public ICommand? SecondaryCommand
	{
		get => GetValue(SecondaryCommandProperty);
		set => SetValue(SecondaryCommandProperty, value);
	}

	/// <summary>
	/// Text of the second way to confirm, in the list of the main button; <c>null</c> for a main button without a list.
	/// </summary>
	public string? SecondaryText
	{
		get => GetValue(SecondaryTextProperty);
		set => SetValue(SecondaryTextProperty, value);
	}

	/// <summary>
	/// Text of the main button.
	/// </summary>
	public string? Text
	{
		get => GetValue(TextProperty);
		set => SetValue(TextProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="CancelCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> CancelCommandProperty = AvaloniaProperty
		.Register<DialogButtons, ICommand?>(name: nameof(CancelCommand));

	/// <summary>
	/// Identifies the <see cref="Command" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> CommandProperty = AvaloniaProperty
		.Register<DialogButtons, ICommand?>(name: nameof(Command));

	/// <summary>
	/// Identifies the <see cref="SecondaryCommand" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<ICommand?> SecondaryCommandProperty = AvaloniaProperty
		.Register<DialogButtons, ICommand?>(name: nameof(SecondaryCommand));

	/// <summary>
	/// Identifies the <see cref="SecondaryText" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> SecondaryTextProperty = AvaloniaProperty
		.Register<DialogButtons, string?>(name: nameof(SecondaryText));

	/// <summary>
	/// Identifies the <see cref="Text" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> TextProperty = AvaloniaProperty
		.Register<DialogButtons, string?>(name: nameof(Text));
	#endregion

	#region Data
	/// <summary>
	/// Pseudo-class of the buttons whose main one has a list with a second way to confirm.
	/// </summary>
	private const string SecondaryPseudoClass = ":secondary";

	/// <summary>
	/// Subscription to the keys of the root of the window the buttons are in, which go to the main button with a list.
	/// </summary>
	private readonly SerialDisposable _keysSubscription = new();
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="InputElement.KeyDownEvent" /> handler of the root of the window.
	/// </summary>
	private void Root_KeyDown(KeyEventArgs e)
	{
		// A split button has no IsDefault, and the hot key it has is lost when it is set before the button joins the tree
		// (Avalonia 12.2.1), so Enter presses the main button with a list here, as it presses a default button.
		if (e.Key != Key.Enter
			|| SecondaryText is null
			|| !IsEffectivelyVisible
			|| Command is not { } command
			|| !command.CanExecute(null))
		{
			return;
		}

		command.Execute(null);

		e.Handled = true;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
	{
		base.OnAttachedToVisualTree(e);

		_keysSubscription.Disposable = (e.RootVisual as InputElement)?
			.GetObservable(KeyDownEvent)
			.Subscribe(Root_KeyDown);
	}

	/// <inheritdoc />
	protected override AutomationPeer OnCreateAutomationPeer() => new NoneAutomationPeer(this);

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
	{
		_keysSubscription.Disposable = null;

		base.OnDetachedFromVisualTree(e);
	}

	/// <inheritdoc />
	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
	{
		base.OnPropertyChanged(change);

		if (change.Property != SecondaryTextProperty)
		{
			return;
		}

		PseudoClasses.Set(SecondaryPseudoClass, change.NewValue is not null);
	}
	#endregion
}
