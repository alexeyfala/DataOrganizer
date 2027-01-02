using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Xaml.Interactivity;
using System;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Linq;

namespace DataOrganizer.UI.Behaviors;

/// <summary>
/// Gives the row of a panel at the bottom of the associated <see cref="Grid" /> its height: nothing while the panel is
/// closed, <see cref="PanelHeight" /> within the limits of the window while it is open. The row above the panel is the
/// star row of the grid.
/// </summary>
internal sealed class BottomPanelRowBehavior : StyledElementBehavior<Grid>
{
	#region Properties
	/// <summary>
	/// <c>True</c> while the panel is shown.
	/// </summary>
	public bool IsOpen
	{
		get => GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	/// <summary>
	/// Height of the open panel, its splitter included. A drag of the splitter changes it, and a limit lowers it for good:
	/// it does not come back when the window grows.
	/// </summary>
	public double PanelHeight
	{
		get => GetValue(PanelHeightProperty);
		set => SetValue(PanelHeightProperty, value);
	}

	/// <summary>
	/// Index of the row of the panel.
	/// </summary>
	public int Row
	{
		get => GetValue(RowProperty);
		set => SetValue(RowProperty, value);
	}
	#endregion

	#region Styled Properties
	/// <summary>
	/// Identifies the <see cref="IsOpen" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<bool> IsOpenProperty = AvaloniaProperty
		.Register<BottomPanelRowBehavior, bool>(name: nameof(IsOpen));

	/// <summary>
	/// Identifies the <see cref="PanelHeight" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<double> PanelHeightProperty = AvaloniaProperty
		.Register<BottomPanelRowBehavior, double>(name: nameof(PanelHeight));

	/// <summary>
	/// Identifies the <see cref="Row" /> avalonia property.
	/// </summary>
	public static readonly StyledProperty<int> RowProperty = AvaloniaProperty
		.Register<BottomPanelRowBehavior, int>(name: nameof(Row));
	#endregion

	#region Data
	/// <summary>
	/// Largest share of the height of the window that the panel takes.
	/// </summary>
	private const double MaxWindowShare = 2.0 / 3.0;

	/// <summary>
	/// Least height left above the panel.
	/// </summary>
	private const double MinHeightAbove = 120.0;

	/// <summary>
	/// Least height of the panel: its splitter, the search box, the totals and three results.
	/// </summary>
	private const double MinPanelHeight = 168.0;

	/// <summary>
	/// Subscriptions to the grid and to the row of the panel while the behavior is attached.
	/// </summary>
	private readonly CompositeDisposable _subscriptions = [];
	#endregion

	#region Constructors
	/// <summary>
	/// Follows <see cref="IsOpen" />.
	/// </summary>
	public BottomPanelRowBehavior()
	{
		this
			.GetObservable(IsOpenProperty)
			.Subscribe(_ => UpdateRow());
	}
	#endregion

	#region Event Handlers
	/// <summary>
	/// <see cref="Control.SizeChanged" /> handler of <see cref="StyledElementBehavior{T}.AssociatedObject" />.
	/// </summary>
	private void AssociatedObject_SizeChanged(SizeChangedEventArgs e) => UpdateRow();

	/// <summary>
	/// <see cref="RowDefinition.HeightProperty" /> changed handler of the row of the panel, whose height the splitter sets.
	/// </summary>
	private void HeightProperty_Changed(GridLength value)
	{
		if (!IsOpen)
		{
			return;
		}

		SetCurrentValue(PanelHeightProperty, value.Value);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	protected override void OnAttachedToVisualTree()
	{
		base.OnAttachedToVisualTree();

		if (AssociatedObject is not { } grid)
		{
			return;
		}

		grid
			.GetObservable(Control.SizeChangedEvent)
			.Subscribe(AssociatedObject_SizeChanged)
			.DisposeWith(_subscriptions);

		// Without the height the row has at the moment: it is the one of a closed panel, and an open panel would take it over.
		grid
			.RowDefinitions[Row]
			.GetObservable(RowDefinition.HeightProperty)
			.Skip(1)
			.Subscribe(HeightProperty_Changed)
			.DisposeWith(_subscriptions);

		UpdateRow();
	}

	/// <inheritdoc />
	protected override void OnDetachedFromVisualTree()
	{
		// Clear, not Dispose: the next OnAttachedToVisualTree subscribes into the same _subscriptions.
		_subscriptions.Clear();

		base.OnDetachedFromVisualTree();
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the largest height the panel may take now in the grid that shares its height with the panel.
	/// </summary>
	private static double GetMaxHeight(Grid grid, RowDefinition row)
	{
		double windowHeight = TopLevel
			.GetTopLevel(grid)?
			.ClientSize
			.Height ?? 0.0;

		double otherRows = grid
			.RowDefinitions
			.Where(x => x != row && !x.Height.IsStar)
			.Sum(static x => x.ActualHeight);

		double limit = Math.Min(windowHeight * MaxWindowShare, grid.Bounds.Height - otherRows - MinHeightAbove);

		return Math.Max(limit, MinPanelHeight);
	}

	/// <summary>
	/// Sets the height of the row and its limits, which stop the splitter too.
	/// </summary>
	private void UpdateRow()
	{
		// The height of a closed panel waits for its opening untouched.
		if (AssociatedObject is not { Bounds.Height: > 0.0 } grid)
		{
			return;
		}

		RowDefinition row = grid.RowDefinitions[Row];

		if (!IsOpen)
		{
			row.MinHeight = 0.0;

			row.Height = new GridLength(0.0);

			return;
		}

		double maxHeight = GetMaxHeight(grid, row);

		row.MaxHeight = maxHeight;

		row.MinHeight = MinPanelHeight;

		row.Height = new GridLength(Math.Clamp(PanelHeight, MinPanelHeight, maxHeight));
	}
	#endregion
}
