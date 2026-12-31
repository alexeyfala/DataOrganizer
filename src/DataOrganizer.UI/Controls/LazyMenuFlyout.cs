using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.LogicalTree;
using System.ComponentModel;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// A flyout whose content is built from <see cref="MenuTemplate" /> anew each time it opens and dropped when it closes.
/// </summary>
internal sealed class LazyMenuFlyout : Flyout
{
	#region Properties
	/// <summary>
	/// Template the content is built from each time the flyout opens; it gets the data of the target.
	/// </summary>
	public IDataTemplate? MenuTemplate
	{
		get => GetValue(MenuTemplateProperty);
		set => SetValue(MenuTemplateProperty, value);
	}

	/// <summary>
	/// <c>True</c> when the target takes the focus back once the menu closes, as a text box whose menu acted on it.
	/// </summary>
	public bool ReturnsFocus
	{
		get => GetValue(ReturnsFocusProperty);
		set => SetValue(ReturnsFocusProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="MenuTemplate" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IDataTemplate?> MenuTemplateProperty = AvaloniaProperty
		.Register<LazyMenuFlyout, IDataTemplate?>(name: nameof(MenuTemplate));

	/// <summary>
	/// Identifies the <see cref="ReturnsFocus" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> ReturnsFocusProperty = AvaloniaProperty
		.Register<LazyMenuFlyout, bool>(name: nameof(ReturnsFocus));
	#endregion

	#region Data
	/// <summary>
	/// Style class of the card of a menu, which gives every menu of the app its look.
	/// </summary>
	private const string MenuCardClass = "MenuCardStyle";
	#endregion

	#region Constructors
	/// <summary>
	/// Lets a click outside the flyout reach the place it falls on.
	/// </summary>
	static LazyMenuFlyout()
	{
		// A click outside closes the menu and still reaches the place it falls on.
		OverlayDismissEventPassThroughProperty.OverrideDefaultValue<LazyMenuFlyout>(true);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override Control CreatePresenter()
	{
		Control presenter = base.CreatePresenter();

		// Every menu takes its look from one style, wherever it opens.
		presenter
			.Classes
			.Add(MenuCardClass);

		// Screen readers and UI Automation see one menu around its items, not loose buttons of the window.
		AutomationProperties.SetAccessibilityView(presenter, AccessibilityView.Control);

		AutomationProperties.SetControlTypeOverride(presenter, AutomationControlType.Menu);

		return presenter;
	}

	/// <inheritdoc />
	protected override void OnClosed()
	{
		if (MenuTemplate is not null)
		{
			Content = null;
		}

		base.OnClosed();

		// A submenu takes the focus when it opens and gives it back to nobody, so the menu it came from would miss the next
		// Esc; the button of that menu that opened the submenu gets the focus back, as does a target that asks for it.
		if (Target is not { } target || (!ReturnsFocus && target.FindLogicalAncestorOfType<FlyoutPresenter>() is null))
		{
			return;
		}

		target.Focus();
	}

	/// <inheritdoc />
	protected override void OnOpened()
	{
		base.OnOpened();

		if (Popup.Child is not { } presenter)
		{
			return;
		}

		presenter.Focusable = false;

		// The first enabled item takes the focus next. Without one the menu takes it itself, or Esc would miss the menu.
		presenter.Focusable = FocusManager.FindFirstFocusableElement(presenter) is null;
	}

	/// <inheritdoc />
	protected override void OnOpening(CancelEventArgs args)
	{
		base.OnOpening(args);

		object? data = Target?.DataContext;

		if (args.Cancel
			|| MenuTemplate?.Build(data) is not { } menu)
		{
			return;
		}

		// The data is set before the menu enters the tree, so it stays with the menu while the target takes other data.
		menu.DataContext = data;

		Content = menu;
	}
	#endregion
}
