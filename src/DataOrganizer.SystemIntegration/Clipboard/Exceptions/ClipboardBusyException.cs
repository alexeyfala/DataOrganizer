using System;

namespace DataOrganizer.SystemIntegration.Clipboard.Exceptions;

/// <summary>
/// A read of the clipboard failed because another program holds the clipboard open.
/// </summary>
public sealed class ClipboardBusyException : Exception
{
	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardBusyException" /> class.
	/// </summary>
	public ClipboardBusyException()
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardBusyException" /> class.
	/// </summary>
	public ClipboardBusyException(string message) : base(message)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="ClipboardBusyException" /> class.
	/// </summary>
	public ClipboardBusyException(string message, Exception innerException) : base(message, innerException)
	{
	}
	#endregion
}
