using Microsoft.Extensions.DependencyInjection;
using System;

namespace DataOrganizer.UI.Interfaces.Views;

/// <summary>
/// Provides a method for creating view models.
/// </summary>
internal interface IViewModelFactory
{
	#region Methods
	/// <summary>
	/// Creates a view model with its constructor parameters from the application's <see cref="ServiceCollection" />.
	/// The root provider does not track it for disposal, so only the caller calls its <see cref="IDisposable.Dispose" />.
	/// </summary>
	T CreateViewModel<T>();
	#endregion
}
