using Avalonia;
using Avalonia.Logging;
using DataOrganizer.Infrastructure.Diagnostics.Interfaces;
using DataOrganizer.Shared.Extensions;
using DataOrganizer.Shared.Interfaces;
using Serilog;
using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace DataOrganizer.UI.Services;

/// <inheritdoc cref="IAvaloniaLogForwarder" />
internal sealed partial class AvaloniaLogForwarder :
	IAvaloniaLogForwarder,
	IDisposable,
	ILogSink
{
	#region Data
	/// <summary>
	/// Area of the entries about a link or a file that the system did not open: the name of an internal class of Avalonia.
	/// </summary>
	internal const string LauncherArea = "BclLauncher";

	/// <summary>
	/// Lowest level of the entries written to <see cref="ILogger" />: the levels below it carry the values of
	/// properties.
	/// </summary>
	private const LogEventLevel MinimumLevel = LogEventLevel.Warning;

	/// <summary>
	/// Names of the holes of a message template whose values may come from the data, such as the value that a binding
	/// failed to convert: the log lies on the disk in plain text, so only their length reaches it.
	/// </summary>
	private static readonly string[] DataHoles = ["Codepoint", "Message", "Uri", "Value"];

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;

	/// <inheritdoc cref="IPlatform" />
	private readonly IPlatform _platform;

	/// <summary>
	/// Sink of the log of Avalonia that was in place before this one, or <c>null</c> when there was none.
	/// </summary>
	private ILogSink? _previous;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="AvaloniaLogForwarder" /> class.
	/// </summary>
	public AvaloniaLogForwarder(ILogger logger, IPlatform platform)
	{
		_logger = logger;

		_platform = platform;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose()
	{
		if (Logger.Sink != this)
		{
			return;
		}

		Logger.Sink = _previous;
	}

	/// <inheritdoc />
	public bool IsEnabled(LogEventLevel level, string area)
	{
		return level >= MinimumLevel || _previous?.IsEnabled(level, area) == true;
	}

	/// <inheritdoc />
	public void Log(
		LogEventLevel level,
		string area,
		object? source,
		string messageTemplate)
	{
		_previous?.Log(
			level,
			area,
			source,
			messageTemplate);

		Write(
			level,
			area,
			source,
			messageTemplate,
			[]);
	}

	/// <inheritdoc />
	public void Log(
		LogEventLevel level,
		string area,
		object? source,
		string messageTemplate,
		params object?[] propertyValues)
	{
		_previous?.Log(
			level,
			area,
			source,
			messageTemplate,
			propertyValues);

		Write(
			level,
			area,
			source,
			messageTemplate,
			propertyValues);
	}

	/// <inheritdoc />
	public void StartForwarding()
	{
		_previous = Logger.Sink;

		Logger.Sink = this;
	}

	/// <summary>
	/// <c>True</c> for an error of IBus about the input context of a popup or a window that closes on Linux: ibus-portal
	/// answers its destruction with an error, and the calls queued before it reach the context after it is gone.
	/// </summary>
	internal static bool IsIBusClosingNoise(string area, string messageTemplate)
	{
		const string imeArea = "IME";

		const string callFailure = "Error:";

		const string destroyFailure = "Error while destroying the context:";

		const string destroyReply = "Method Destroy is not implemented on interface org.freedesktop.IBus.Service";

		const string unknownMethod = "org.freedesktop.DBus.Error.UnknownMethod";

		const string contextPath = "/org/freedesktop/IBus/InputContext_";

		// GLib words a missing context in the language of the system, so it is known by the name of the error and the path.
		return area == imeArea
			&& (messageTemplate.StartsWith(callFailure, StringComparison.Ordinal)
				|| messageTemplate.StartsWith(destroyFailure, StringComparison.Ordinal))
			&& (messageTemplate.Contains(destroyReply, StringComparison.Ordinal)
				|| (messageTemplate.Contains(unknownMethod, StringComparison.Ordinal)
					&& messageTemplate.Contains(contextPath, StringComparison.Ordinal)));
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Returns the type and the name of the element an entry comes from.
	/// </summary>
	private static string DescribeSource(object? source)
	{
		return source switch
		{
			null => string.Empty,
			StyledElement { Name: { } name } => $" ({source.GetType().Name} #{name})",
			_ => $" ({source.GetType().Name})"
		};
	}

	/// <summary>
	/// Returns the value of a hole as it is, or only its length or its type when its text may come from the data.
	/// </summary>
	private static string DescribeValue(
		string area,
		string hole,
		object? value)
	{
		// The message of the exception holds the link that did not open.
		if (area == LauncherArea && value is Exception exception)
		{
			return exception.GetType().Name;
		}

		if (value?.ToString() is not { } text)
		{
			return "null";
		}

		return DataHoles.Contains(hole) ? $"({text.Length} characters)" : $"'{text}'";
	}

	/// <summary>
	/// Matches a hole of a message template, or a doubled brace that stands for a single one.
	/// </summary>
	[GeneratedRegex(@"\{\{|\}\}|\{[$@]?(?<name>[^{}:,]*)[^{}]*\}")]
	private static partial Regex HoleRegex();

	/// <summary>
	/// Returns the text of an entry, with the texts that may come from the data left out.
	/// </summary>
	private static string Render(
		string area,
		object? source,
		string messageTemplate,
		object?[] propertyValues)
	{
		int index = 0;

		string message = HoleRegex().Replace(messageTemplate, x => x.Value switch
		{
			"{{" => "{",
			"}}" => "}",
			_ => DescribeValue(area, x.Groups["name"].Value, propertyValues.ElementAtOrDefault(index++))
		});

		return $"[{area}] {message}{DescribeSource(source)}";
	}

	/// <summary>
	/// Writes an entry to <see cref="ILogger" /> when its level is high enough and it is no known noise, with its source
	/// at the end, as every entry of the application.
	/// </summary>
	private void Write(
		LogEventLevel level,
		string area,
		object? source,
		string messageTemplate,
		object?[] propertyValues)
	{
		if (level < MinimumLevel || (_platform.IsLinux && IsIBusClosingNoise(area, messageTemplate)))
		{
			return;
		}

		string text = Render(
			area,
			source,
			messageTemplate,
			propertyValues);

		if (level == LogEventLevel.Warning)
		{
			_logger.LogWarning(text);

			return;
		}

		// A fatal entry goes as an error, since there is no method for it; the errors of Avalonia do not stop the debugger.
		_logger.LogError(text, breakInDebugger: false);
	}
	#endregion
}
