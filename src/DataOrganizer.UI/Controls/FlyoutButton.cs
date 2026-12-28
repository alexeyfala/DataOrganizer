using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using DataOrganizer.UI.Helpers.Views;
using Material.Icons;
using Material.Icons.Avalonia;
using System;
using System.Globalization;
using System.Linq;

namespace DataOrganizer.UI.Controls;

/// <summary>
/// A menu-style button that builds its content from <see cref="Icon" /> and <see cref="Header" />,
/// and closes the flyout it sits in, with every flyout above it, when clicked, unless it opens a flyout of its own.
/// </summary>
internal sealed class FlyoutButton : Button
{
	#region Properties
	/// <summary>
	/// Keys of the command, shown right of <see cref="Header" />, or added to the tip of a button without one.
	/// </summary>
	public string? Gesture
	{
		get => GetValue(GestureProperty);
		set => SetValue(GestureProperty, value);
	}

	/// <summary>
	/// Header.
	/// </summary>
	public string? Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	/// <summary>
	/// Icon left of <see cref="Header" />; <see langword="null" /> shows the header alone.
	/// </summary>
	public MaterialIconKind? Icon
	{
		get => GetValue(IconProperty);
		set => SetValue(IconProperty, value);
	}

	/// <summary>
	/// Color of <see cref="Icon" />; <see langword="null" /> gives it the color of the text.
	/// </summary>
	public IBrush? IconForeground
	{
		get => GetValue(IconForegroundProperty);
		set => SetValue(IconForegroundProperty, value);
	}

	/// <inheritdoc />
	protected override Type StyleKeyOverride { get; } = typeof(Button);
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="Gesture" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> GestureProperty = AvaloniaProperty
		.Register<FlyoutButton, string?>(name: nameof(Gesture));

	/// <summary>
	/// Identifies the <see cref="Header" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<string?> HeaderProperty = AvaloniaProperty
		.Register<FlyoutButton, string?>(name: nameof(Header));

	/// <summary>
	/// Identifies the <see cref="IconForeground" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<IBrush?> IconForegroundProperty = AvaloniaProperty
		.Register<FlyoutButton, IBrush?>(name: nameof(IconForeground));

	/// <summary>
	/// Identifies the <see cref="Icon" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<MaterialIconKind?> IconProperty = AvaloniaProperty
		.Register<FlyoutButton, MaterialIconKind?>(name: nameof(Icon));
	#endregion

	#region Data
	/// <summary>
	/// Style class of the text with the keys.
	/// </summary>
	private const string GestureClass = "GestureInFlyoutTextBlockStyle";

	/// <summary>
	/// Gap between the header and the keys.
	/// </summary>
	private const double GestureSpacing = 24.0;

	/// <summary>
	/// Style class of a menu item, which gives every menu item of the app its look.
	/// </summary>
	private const string MenuItemClass = "MenuItemStyle";
	#endregion

	#region Constructors
	/// <summary>
	/// Marks the button as a menu item, as a style picks the button by its style key alone, which is that of a button.
	/// </summary>
	public FlyoutButton() => Classes.Add(MenuItemClass);
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnClick()
	{
		base.OnClick();

		// A button that opens a submenu leaves the menus open.
		if (Flyout is not null)
		{
			return;
		}

		// The menu of the button and every menu above it, however each was shown; a closed menu cuts the chain of
		// parents, so the menus are collected first.
		foreach (Popup popup in this
			.GetLogicalAncestors()
			.OfType<FlyoutPresenter>()
			.Select(x => x.Parent)
			.OfType<Popup>()
			.ToArray())
		{
			popup.Close();
		}
	}

	/// <inheritdoc />
	protected override AutomationPeer OnCreateAutomationPeer() => new FlyoutButtonAutomationPeer(this);

	/// <inheritdoc />
	protected override void OnInitialized()
	{
		base.OnInitialized();

		// A button without a header has only its tip to show the keys in.
		if (Header is not null
			|| Gesture is not { } gesture
			|| ToolTip.GetTip(this) is not string tip)
		{
			return;
		}

		ToolTip.SetTip(this, string.Format(
			CultureInfo.CurrentCulture,
			UiConstants.TipWithKeysFormat,
			tip,
			gesture));
	}

	/// <inheritdoc />
	protected override void OnLoaded(RoutedEventArgs e)
	{
		base.OnLoaded(e);

		if (Content is not null)
		{
			return;
		}

		StackPanel stackPanel = new()
		{
			Orientation = Orientation.Horizontal,
			Spacing = 10.0
		};

		if (Icon is { } kind)
		{
			MaterialIcon icon = new()
			{
				Kind = kind,
				IconSize = FontSize
			};

			if (IconForeground is { } foreground)
			{
				icon.Foreground = foreground;
			}

			stackPanel
				.Children
				.Add(icon);
		}

		stackPanel.Children.Add(new TextBlock
		{
			Text = Header
		});

		if (Gesture is not { } gesture)
		{
			Content = stackPanel;

			return;
		}

		// The keys stand at the right edge, which the content reaches only when it stretches.
		HorizontalContentAlignment = HorizontalAlignment.Stretch;

		TextBlock keys = new()
		{
			Margin = new Thickness(GestureSpacing, 0.0, 0.0, 0.0),
			Text = gesture
		};

		keys
			.Classes
			.Add(GestureClass);

		DockPanel.SetDock(keys, Dock.Right);

		Content = new DockPanel
		{
			Children =
			{
				keys,
				stackPanel
			}
		};
	}
	#endregion
}
