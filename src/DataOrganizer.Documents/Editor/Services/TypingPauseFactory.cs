using DataOrganizer.Documents.Editor.Interfaces;
using DataOrganizer.Shared.Threading.Interfaces;
using System;

namespace DataOrganizer.Documents.Editor.Services;

/// <inheritdoc cref="ITypingPauseFactory" />
internal sealed class TypingPauseFactory : ITypingPauseFactory
{
	#region Data
	/// <inheritdoc cref="IDispatcherAccessor" />
	private readonly IDispatcherAccessor _dispatcher;

	/// <inheritdoc cref="TimeProvider" />
	private readonly TimeProvider _timeProvider;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="TypingPauseFactory" /> class.
	/// </summary>
	public TypingPauseFactory(IDispatcherAccessor dispatcher, TimeProvider timeProvider)
	{
		_dispatcher = dispatcher;

		_timeProvider = timeProvider;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public ITypingPause Create(Action action) => new TypingPause(action, _dispatcher, _timeProvider);
	#endregion
}
