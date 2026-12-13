using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using AwesomeAssertions;
using DataOrganizer.UI.UnitTests.TestHelpers;
using Material.Styles.Themes;
using Material.Styles.Themes.Base;
using System.Threading.Tasks;

namespace DataOrganizer.UI.UnitTests.Guards;

/// <summary>
/// Guards that the fill of a row of the dataset list follows the theme of the app.
/// </summary>
[TestFixture]
internal sealed class PointerOverBackgroundStyleTests
{
	#region Data
	/// <summary>
	/// Key of the body brush of the Material theme, which Material recolors in place when the theme changes.
	/// </summary>
	private const string BodyBrushKey = "MaterialBodyBrush";

	/// <summary>
	/// Key of the body color of the Material theme, which Material sets at once when the theme changes.
	/// </summary>
	private const string BodyColorKey = "MaterialBodyColor";

	/// <summary>
	/// Class of a row that shows its states by its fill.
	/// </summary>
	private const string RowClass = "PointerOverBackgroundStyle";

	/// <summary>
	/// Class of the selected row.
	/// </summary>
	private const string SelectedClass = "selected";
	#endregion

	#region Methods
	/// <summary>
	/// <c>PointerOverBackgroundStyle</c>: a selected row and a row under the pointer take the body color of the theme
	/// in force, after a switch of the theme while the app runs too.
	/// </summary>
	[AvaloniaTest]
	public async Task PointerOverBackgroundStyle_Fills_The_Row_With_The_Body_Color_Of_The_Theme([Values] bool isSelected)
	{
		// Arrange
		Application application = Application.Current!;

		MaterialTheme theme = application.LocateMaterialTheme<MaterialTheme>();

		BaseThemeMode savedBaseTheme = theme.BaseTheme;

		application
			.TryGetResource(BodyBrushKey, application.ActualThemeVariant, out object? bodyBrush)
			.Should()
			.BeTrue();

		ISolidColorBrush body = (ISolidColorBrush)bodyBrush!;

		Color savedBody = body.Color;

		// A field of a record takes the pointer by its transparent background, as this one does.
		Border field = new()
		{
			Background = Brushes.Transparent,
			Height = 20.0,
			Width = 100.0
		};

		Grid row = new()
		{
			Children = { field },
			Classes = { RowClass }
		};

		if (isSelected)
		{
			row.Classes.Add(SelectedClass);
		}

		// Material recolors its brushes over a transition of the render clock, which follows real time: a frame forced
		// in a headless test moves it only by the time passed since the last one.
		bool IsFilledWith(Color color)
		{
			AvaloniaHeadlessPlatform.ForceRenderTimerTick();

			return ((ISolidColorBrush)row.Background!).Color == color;
		}

		bool IsBodyBack()
		{
			AvaloniaHeadlessPlatform.ForceRenderTimerTick();

			return body.Color == savedBody;
		}

		try
		{
			theme.BaseTheme = BaseThemeMode.Light;

			Window window = HeadlessWindow.Show(row);

			window.MouseMove(window.CenterOf(field), RawInputModifiers.None);

			Dispatcher
				.UIThread
				.RunJobs();

			Color lightFill = ((ISolidColorBrush)row.Background!).Color;

			// Act
			theme.BaseTheme = BaseThemeMode.Dark;

			Dispatcher
				.UIThread
				.RunJobs();

			application
				.TryGetResource(BodyColorKey, application.ActualThemeVariant, out object? darkBody)
				.Should()
				.BeTrue();

			_ = await Dispatcher
				.UIThread
				.RunJobsUntilAsync(() => IsFilledWith((Color)darkBody!));

			// Assert
			row.Background
				.Should()
				.BeAssignableTo<ISolidColorBrush>()
				.Which
				.Color
				.Should()
				.NotBe(lightFill)
				.And
				.Be((Color)darkBody!);
		}
		finally
		{
			theme.BaseTheme = savedBaseTheme;

			// The tests that follow read the colors of the theme.
			_ = await Dispatcher
				.UIThread
				.RunJobsUntilAsync(IsBodyBack);
		}
	}
	#endregion
}
