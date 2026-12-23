using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace DataOrganizer.UI.Interfaces.Views;

/// <summary>
/// Provides methods for creating views and their view models.
/// </summary>
internal interface IViewFactory : IViewModelFactory
{
	#region Methods
	/// <summary>
	/// Creates a <see cref="UserControl" /> with its constructor parameters from the application's
	/// <see cref="ServiceCollection" />, except those given in <paramref name="args" />, which are matched by type.
	/// The root provider does not track the control for disposal.
	/// </summary>
	T CreateUserControl<T>(params object[] args) where T : UserControl;

	/// <summary>
	/// Creates a <see cref="Window" /> with its constructor parameters from the application's
	/// <see cref="ServiceCollection" />, except those given in <paramref name="args" />, which are matched by type.
	/// The root provider does not track the window for disposal.
	/// </summary>
	T CreateWindow<T>(params object[] args) where T : Window;
	#endregion
}
