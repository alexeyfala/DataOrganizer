using DataOrganizer.Shared.Threading.Enums;
using DataOrganizer.Shared.Threading.Interfaces;
using System;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.UnitTests.Threading.TestHelpers.Fakes;

/// <summary>
/// Fake <see cref="IDispatcherAccessor" /> that runs posted work at once on the calling thread.
/// </summary>
internal sealed class InlineDispatcherAccessor : IDispatcherAccessor
{
	#region Methods
	/// <inheritdoc />
	public void Post(Action action, UiPriority priority = default) => action();

	/// <inheritdoc />
	public Task PostAsync(Action action, UiPriority priority = default)
	{
		action();

		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task PostAsync(Func<Task> func, UiPriority priority = default)
	{
		return func();
	}

	/// <inheritdoc />
	public Task<TResult> PostAsync<TResult>(Func<TResult> func, UiPriority priority = default)
	{
		return Task.FromResult(func());
	}

	/// <inheritdoc />
	public Task<TResult> PostAsync<TResult>(Func<Task<TResult>> func, UiPriority priority = default)
	{
		return func();
	}
	#endregion
}
