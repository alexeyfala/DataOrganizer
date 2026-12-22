using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.Styling;
using DataOrganizer.UI.Extensions;
using System;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.UI.Helpers.Views;

/// <summary>
/// Animations of the color of a brush.
/// </summary>
internal static class BrushAnimations
{
	#region Methods
	/// <summary>
	/// Applies a <see cref="Colors.LimeGreen" /> animation with 2.0 seconds duration to a property.
	/// </summary>
	public static Task ApplyHighlightAnimationAsync(Expression<Func<Animatable?>> expression, CancellationToken token = default)
	{
		return ApplyColorAnimationAsync(
			expression,
			Colors.LimeGreen,
			Colors.Transparent,
			2.0,
			token);
	}

	/// <summary>
	/// Starts <see cref="ApplyHighlightAnimationAsync" /> without waiting for its end.
	/// </summary>
	public static void StartHighlight(Expression<Func<Animatable?>> expression)
	{
		// The task of Animation.RunAsync faults only for an infinite animation, and a cancel completes it, so nothing is
		// lost with it.
		_ = ApplyHighlightAnimationAsync(expression);
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Applies a color animation to a property.
	/// </summary>
	private static Task ApplyColorAnimationAsync(
		Expression<Func<Animatable?>> expression,
		Color fromColor,
		Color toColor,
		double duration,
		CancellationToken token)
	{
		// The expression may be null, so it is initialized at the beginning.
		expression.SetValue(new SolidColorBrush());

		if (expression.Compile()() is not Animatable target)
		{
			return Task.CompletedTask;
		}

		Animation animation = new()
		{
			Duration = TimeSpan.FromSeconds(duration)
		};

		animation.Children.Add(new()
		{
			Cue = new(0.0),
			Setters =
			{
				new Setter
				{
					Property = SolidColorBrush.ColorProperty,
					Value = fromColor
				}
			}
		});

		animation.Children.Add(new()
		{
			Cue = new(1.0),
			Setters =
			{
				new Setter
				{
					Property = SolidColorBrush.ColorProperty,
					Value = toColor
				}
			}
		});

		return animation.RunAsync(target, token);
	}
	#endregion
}
