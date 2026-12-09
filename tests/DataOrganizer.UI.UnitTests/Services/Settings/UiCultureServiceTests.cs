using Autofac.Extras.Moq;
using AvaloniaEdit;
using AwesomeAssertions;
using DataOrganizer.Shared.Properties;
using DataOrganizer.UI.Services.Settings;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace DataOrganizer.UI.UnitTests.Services.Settings;

/// <summary>
/// Tests of <see cref="UiCultureService" /> type.
/// </summary>
[TestFixture]
internal sealed class UiCultureServiceTests
{
	#region Data
	/// <inheritdoc cref="_resourceCulture" />
	private CultureInfo _currentThreadCulture = CultureInfo.CurrentUICulture;

	/// <inheritdoc cref="_resourceCulture" />
	private CultureInfo? _defaultThreadCulture;

	/// <summary>
	/// Culture state captured before a test to be restored afterwards.
	/// </summary>
	private CultureInfo? _resourceCulture;

	/// <inheritdoc cref="_resourceCulture" />
	private CultureInfo? _searchPanelCulture;
	#endregion

	#region Methods
	/// <summary>
	/// <see cref="UiCultureService.Apply" />: exposes the applied culture through
	/// <see cref="UiCultureService.Current" />.
	/// </summary>
	[Test]
	public void Apply_Exposes_Applied_Culture()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		UiCultureService sut = mock.Create<UiCultureService>();

		// Act
		sut.Apply("ru-ru");

		// Assert
		sut.Current
			.Name
			.Should()
			.Be("ru-RU");
	}

	/// <summary>
	/// <see cref="UiCultureService.Apply" />: Russian leaves no text of the search panel of the editors in English, as the
	/// package brings no Russian texts of its own.
	/// </summary>
	[Test]
	public void Apply_Leaves_No_Text_Of_The_Search_Panel_In_English()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		UiCultureService sut = mock.Create<UiCultureService>();

		ResourceManager texts = SR.ResourceManager;

		// Act
		sut.Apply("ru-ru");

		// Assert
		texts
			.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)!
			.Cast<DictionaryEntry>()
			.Select(static x => (string)x.Key)
			.Where(x => texts.GetString(x, SR.Culture) == texts.GetString(x, CultureInfo.InvariantCulture))
			.Should()
			.HaveCount(0);
	}

	/// <summary>
	/// <see cref="UiCultureService.Apply" />: applies the culture to threads started later.
	/// </summary>
	[Test]
	public void Apply_Sets_Culture_For_New_Threads()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		UiCultureService sut = mock.Create<UiCultureService>();

		// Act
		sut.Apply("ru-ru");

		// Assert
		CultureInfo.DefaultThreadCurrentUICulture
			.Should()
			.BeSameAs(sut.Current);
	}

	/// <summary>
	/// <see cref="UiCultureService.Apply" />: localized resources are read in the applied culture.
	/// </summary>
	[Test]
	public void Apply_Sets_Culture_For_Resources()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		UiCultureService sut = mock.Create<UiCultureService>();

		// Act
		sut.Apply("ru-ru");

		// Assert
		Strings.Culture
			.Should()
			.BeSameAs(sut.Current);
	}

	/// <summary>
	/// <see cref="UiCultureService.Apply" />: the search panel of the editors reads its texts in the applied culture.
	/// </summary>
	[Test]
	public void Apply_Sets_Culture_For_The_Search_Panel()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		UiCultureService sut = mock.Create<UiCultureService>();

		// Act
		sut.Apply("ru-ru");

		// Assert
		SR.Culture
			.Should()
			.BeSameAs(sut.Current);
	}

	/// <summary>
	/// <see cref="UiCultureService.Current" />: falls back to the ambient UI culture until applied.
	/// </summary>
	[Test]
	public void Current_Falls_Back_To_Ambient_Culture()
	{
		// Arrange
		using AutoMock mock = AutoMock.GetLoose();

		// Act
		UiCultureService sut = mock.Create<UiCultureService>();

		// Assert
		sut.Current
			.Should()
			.BeSameAs(CultureInfo.CurrentUICulture);
	}

	/// <summary>
	/// Saves the cultures that the tests change.
	/// </summary>
	[SetUp]
	public void SetUp()
	{
		_resourceCulture = Strings.Culture;

		_searchPanelCulture = SR.Culture;

		_defaultThreadCulture = CultureInfo.DefaultThreadCurrentUICulture;

		_currentThreadCulture = CultureInfo.CurrentUICulture;
	}

	/// <summary>
	/// Restores the cultures that the tests changed.
	/// </summary>
	[TearDown]
	public void TearDown()
	{
		Strings.Culture = _resourceCulture;

		SR.Culture = _searchPanelCulture;

		CultureInfo.DefaultThreadCurrentUICulture = _defaultThreadCulture;

		CultureInfo.CurrentUICulture = _currentThreadCulture;
	}
	#endregion
}
