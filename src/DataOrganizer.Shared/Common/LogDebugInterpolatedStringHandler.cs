using Serilog;
using Serilog.Events;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace DataOrganizer.Shared.Common;

/// <summary>
/// Interpolated string handler that builds the message only when <see cref="LogEventLevel.Debug" /> logging is enabled.
/// </summary>
[InterpolatedStringHandler]
[ExcludeFromCodeCoverage(Justification = "Only skips formatting while debug logging is off")]
public ref struct LogDebugInterpolatedStringHandler
{
	#region Data
	/// <summary>
	/// <c>True</c> when logging is enabled.
	/// </summary>
	private readonly bool _isEnabled;

	/// <inheritdoc cref="DefaultInterpolatedStringHandler" />
	private DefaultInterpolatedStringHandler _inner;
	#endregion

	#region Constructors
	/// <summary>
	/// Starts the message only while Debug logging is enabled, which <paramref name="handlerIsValid" /> reports.
	/// </summary>
	public LogDebugInterpolatedStringHandler(
		int literalLength,
		int formattedCount,
		ILogger logger,
		out bool handlerIsValid)
	{
		_isEnabled = logger.IsEnabled(LogEventLevel.Debug);

		handlerIsValid = _isEnabled;

		_inner = _isEnabled
			? new DefaultInterpolatedStringHandler(literalLength, formattedCount)
			: default;
	}
	#endregion

	#region Methods
	/// <summary>
	/// Appends an interpolated hole value.
	/// </summary>
	/// <remarks>
	/// Invoked by compiler-generated code when expanding an interpolated string; not called explicitly.
	/// </remarks>
	public void AppendFormatted<T>(T value) => _inner.AppendFormatted(value);

	/// <summary>
	/// Appends a literal fragment of the interpolated string.
	/// </summary>
	/// <remarks>
	/// Invoked by compiler-generated code when expanding an interpolated string; not called explicitly.
	/// </remarks>
	public void AppendLiteral(string value) => _inner.AppendLiteral(value);

	/// <summary>
	/// Returns the built message and releases the rented buffer.
	/// </summary>
	internal string ToStringAndClear() => _inner.ToStringAndClear();
	#endregion
}
