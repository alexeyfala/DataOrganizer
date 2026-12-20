using AvaloniaEdit;
using DataOrganizer.Infrastructure.Settings.Interfaces;
using DataOrganizer.Shared.Properties;
using System.Globalization;

namespace DataOrganizer.UI.Services.Settings;

/// <inheritdoc cref="IUiCultureService" />
public sealed class UiCultureService : IUiCultureService
{
	#region Properties
	/// <summary>
	/// Currently applied UI culture.
	/// </summary>
	public CultureInfo Current { get; private set; } = CultureInfo.CurrentUICulture;
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Apply(string language)
	{
		Current = CultureInfo.GetCultureInfo(language);

		// The only writer of the resource culture; must run before any XAML is parsed.
		Strings.Culture = Current;

		// The search panel of the text editors reads its texts when it opens.
		SR.Culture = Current;

		// The current thread keeps the culture it was started with, hence both assignments.
		CultureInfo.CurrentUICulture = Current;

		CultureInfo.DefaultThreadCurrentUICulture = Current;
	}
	#endregion
}
