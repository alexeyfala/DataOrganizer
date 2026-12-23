using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using System;

namespace DataOrganizer.Infrastructure.AppInstance.Services;

/// <inheritdoc cref="IProcessTerminator" />
internal sealed class ProcessTerminator : IProcessTerminator
{
	#region Methods
	/// <inheritdoc />
	public void Terminate() => Environment.Exit(0);
	#endregion
}
