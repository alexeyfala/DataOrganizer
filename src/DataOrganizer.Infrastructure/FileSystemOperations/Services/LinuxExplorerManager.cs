using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Shared.Interfaces;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Abstractions;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace DataOrganizer.Infrastructure.FileSystemOperations.Services;

/// <summary>
/// Brings an already opened file manager window to the front through X11 and reveals files through the D-Bus
/// <c>FileManager1.ShowItems</c> call.
/// </summary>
public sealed partial class LinuxExplorerManager : IExplorerManager
{
	#region Data
	/// <summary>
	/// X11 predefined atom <c>XA_CARDINAL</c> (= 6).
	/// </summary>
	private const IntPtr AtomCardinal = 6;

	/// <summary>
	/// X11 predefined atom <c>XA_STRING</c> (= 31).
	/// </summary>
	private const IntPtr AtomString = 31;

	/// <summary>
	/// X11 predefined atom <c>XA_WINDOW</c> (= 33).
	/// </summary>
	private const IntPtr AtomWindow = 33;

	/// <summary>
	/// X11 predefined atom <c>XA_WM_NAME</c> (= 39).
	/// </summary>
	private const IntPtr AtomWmName = 39;

	/// <summary>
	/// X11 <c>ClientMessage</c> event type.
	/// </summary>
	private const int ClientMessage = 33;

	/// <summary>
	/// X11 <c>SubstructureNotifyMask | SubstructureRedirectMask</c>.
	/// </summary>
	private const long EventMask = (1L << 19) | (1L << 20);

	/// <summary>
	/// Freedesktop <c>org.freedesktop.FileManager1.ShowItems</c> method — opens a file manager
	/// with the given items selected.
	/// </summary>
	private const string FileManager1Method = "org.freedesktop.FileManager1.ShowItems";

	/// <summary>
	/// Freedesktop <c>FileManager1</c> object path.
	/// </summary>
	private const string FileManager1ObjectPath = "/org/freedesktop/FileManager1";

	/// <summary>
	/// Freedesktop <c>FileManager1</c> bus name.
	/// </summary>
	private const string FileManager1Service = "org.freedesktop.FileManager1";

	/// <summary>
	/// EWMH <c>_NET_ACTIVE_WINDOW</c> source indicator: pager / external tool.
	/// </summary>
	private const long NetActiveWindowSourcePager = 2;

	/// <summary>
	/// Length in 32-bit units that reads a window property whole.
	/// </summary>
	private const int WholePropertyLength = 0xFFFFFF;

	/// <summary>
	/// Time budget for a single D-Bus reveal call before it is abandoned.
	/// </summary>
	private static readonly TimeSpan FileManager1CallTimeout = TimeSpan.FromSeconds(5);

	// Stryker disable all : a list of process names; a test per entry would copy it
	/// <summary>
	/// Known file-manager process names compared with <c>/proc/&lt;pid&gt;/comm</c>..
	/// </summary>
	private static readonly string[] KnownFileManagerComms =
	[
		// Fly Files.
		"fly-fm-service",
		"fly-fm",

		// Nautilus (GNOME Files) — Ubuntu, Debian, Fedora and most GNOME-based distros.
		"nautilus",
		"nautilus-bin",
		"Files",

		// Dolphin — KDE Plasma (Kubuntu, KDE neon, openSUSE KDE, Manjaro KDE).
		"dolphin",

		// Nemo — Cinnamon (Linux Mint).
		"nemo",
		"nemo-desktop",

		// Thunar — XFCE (Xubuntu, Manjaro XFCE, MX Linux).
		"thunar",
		"Thunar",

		// Caja — MATE (Ubuntu MATE, Linux Mint MATE).
		"caja",

		// PCManFM-Qt — LXQt (Lubuntu).
		"pcmanfm-qt",

		// PCManFM — LXDE (legacy Lubuntu, Raspberry Pi OS).
		"pcmanfm",

		// Krusader — niche twin-panel KDE manager.
		"krusader"
	];
	// Stryker restore all

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="IProcessRunner" />
	private readonly IProcessRunner _processRunner;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="LinuxExplorerManager" /> class.
	/// </summary>
	public LinuxExplorerManager(IFileSystem fileSystem, IProcessRunner processRunner)
	{
		_fileSystem = fileSystem;

		_processRunner = processRunner;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	/// <remarks>
	/// <paramref name="selectItemPath" /> is ignored: X11 cannot select an item inside an already opened window.
	/// </remarks>
	[ExcludeFromCodeCoverage(Justification = "Talks to the Linux desktop, which tests do not run")]
	public bool TryForegroundFolder(string folderPath, string? selectItemPath = null)
	{
		IntPtr display = IntPtr.Zero;

		try
		{
			if (string.IsNullOrEmpty(folderPath))
			{
				return false;
			}

			string folderName = Path.GetFileName(Path
				.GetFullPath(folderPath)
				.TrimEnd('/'));

			if (string.IsNullOrEmpty(folderName))
			{
				return false;
			}

			display = NativeMethods.XOpenDisplay(IntPtr.Zero);

			if (display == IntPtr.Zero)
			{
				// No X display available (Wayland-only session, headless, etc.).
				return false;
			}

			IntPtr root = NativeMethods.XDefaultRootWindow(display);

			IntPtr atomClientList = NativeMethods.XInternAtom(display, "_NET_CLIENT_LIST", false);

			IntPtr atomActiveWindow = NativeMethods.XInternAtom(display, "_NET_ACTIVE_WINDOW", false);

			IntPtr atomNetWmName = NativeMethods.XInternAtom(display, "_NET_WM_NAME", false);

			IntPtr atomNetWmPid = NativeMethods.XInternAtom(display, "_NET_WM_PID", false);

			IntPtr atomUtf8 = NativeMethods.XInternAtom(display, "UTF8_STRING", false);

			// _NET_CLIENT_LIST holds all top-level windows known to the EWMH-compliant window manager.
			if (ReadProperty(
				display,
				root,
				atomClientList,
				AtomWindow,
				WholePropertyLength,
				ReadLongs) is not { } windows)
			{
				return false;
			}

			foreach (IntPtr window in windows)
			{
				int pid = GetWindowPid(
					display,
					window,
					atomNetWmPid);

				if (pid <= 0)
				{
					continue;
				}

				if (!IsKnownFileManagerProcess(pid))
				{
					continue;
				}

				string? title = GetWindowTitle(
					display,
					window,
					atomNetWmName,
					atomUtf8);

				if (string.IsNullOrEmpty(title))
				{
					continue;
				}

				if (!TitleMatchesFolderName(title, folderName))
				{
					continue;
				}

				if (TryActivateWindow(
					display,
					root,
					window,
					atomActiveWindow))
				{
					_ = NativeMethods.XFlush(display);

					return true;
				}
			}

			return false;
		}
		finally
		{
			if (display != IntPtr.Zero)
			{
				try
				{
					_ = NativeMethods.XCloseDisplay(display);
				}
				catch
				{
				}
			}
		}
	}

	/// <inheritdoc />
	public bool TryRevealFile(string filePath)
	{
		if (string.IsNullOrEmpty(filePath) || !_fileSystem
			.File
			.Exists(filePath))
		{
			return false;
		}

		string uri = new Uri(Path.GetFullPath(filePath)).AbsoluteUri;

		// Primary transport: gdbus (GLib) — present on GTK/GNOME-based desktops.
		if (TryCallShowItems(
			"gdbus",
			[
				"call",
				"--session",
				"--dest", FileManager1Service,
				"--object-path", FileManager1ObjectPath,
				"--method", FileManager1Method,
				$"['{uri}']",
				string.Empty
			]))
		{
			return true;
		}

		// Fallback transport: dbus-send — shipped with the dbus package on virtually every desktop.
		return TryCallShowItems(
			"dbus-send",
			[
				"--session",
				$"--dest={FileManager1Service}",
				"--type=method_call",
				FileManager1ObjectPath,
				FileManager1Method,
				$"array:string:{uri}",
				"string:"
			]);
	}

	/// <summary>
	/// Reads the data of a 32-bit window property as native longs; null for another format.
	/// </summary>
	internal static IntPtr[]? ReadLongs(IntPtr data, int format, int count)
	{
		if (format != 32)
		{
			return null;
		}

		IntPtr[] values = new IntPtr[count];

		// X11 returns 32-bit-format properties as native long array
		// (8 bytes per entry on 64-bit Linux, 4 bytes on 32-bit).
		Marshal.Copy(
			data,
			values,
			0,
			count);

		return values;
	}

	/// <summary>
	/// Decodes the data of a string window property as UTF-8; null for an empty one.
	/// </summary>
	internal static string? ReadUtf8(IntPtr data, int format, int count)
	{
		return count == 0
			? null
			: Marshal.PtrToStringUTF8(data, count);
	}

	/// <summary>
	/// Decides whether a window title belongs to the requested folder.
	/// </summary>
	internal static bool TitleMatchesFolderName(string title, string folderName)
	{
		if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(folderName))
		{
			return false;
		}

		if (title.Equals(folderName, StringComparison.Ordinal))
		{
			return true;
		}

		// Title starts with folder name followed by a space — typical "<name> - <suffix>" format.
		return title.Length > folderName.Length
			&& title.AsSpan(0, folderName.Length).Equals(folderName.AsSpan(), StringComparison.Ordinal)
			&& title[folderName.Length] == ' ';
	}

	/// <summary>
	/// Checks whether the process owning the window is a known file manager
	/// (filters out unrelated apps that might happen to have matching titles).
	/// </summary>
	internal bool IsKnownFileManagerProcess(int pid)
	{
		try
		{
			string commPath = $"/proc/{pid}/comm";

			if (!_fileSystem
				.File
				.Exists(commPath))
			{
				return false;
			}

			string comm = _fileSystem
				.File
				.ReadAllText(commPath)
				.Trim();

			foreach (string knownComm in KnownFileManagerComms)
			{
				if (comm.Equals(knownComm, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}
		catch
		{
			return false;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Reads <c>_NET_WM_PID</c> of the window; zero when it has none.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Talks to the Linux desktop, which tests do not run")]
	private static int GetWindowPid(
		IntPtr display,
		IntPtr window,
		IntPtr property)
	{
		IntPtr[]? values = ReadProperty(
			display,
			window,
			property,
			AtomCardinal,
			1,
			ReadLongs);

		return values is [IntPtr value, ..]
			? (int)value.ToInt64()
			: 0;
	}

	/// <summary>
	/// Reads window title — prefers UTF-8 <c>_NET_WM_NAME</c>, falls back to <c>WM_NAME</c>.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Talks to the Linux desktop, which tests do not run")]
	private static string? GetWindowTitle(
		IntPtr display,
		IntPtr window,
		IntPtr atomNetWmName,
		IntPtr atomUtf8)
	{
		string? title = ReadProperty(
			display,
			window,
			atomNetWmName,
			atomUtf8,
			WholePropertyLength,
			ReadUtf8);

		if (!string.IsNullOrEmpty(title))
		{
			return title;
		}

		return ReadProperty(
			display,
			window,
			AtomWmName,
			AtomString,
			WholePropertyLength,
			ReadUtf8);
	}

	/// <summary>
	/// Reads a window property and parses its data; the default when the window has no such property.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Talks to the Linux desktop, which tests do not run")]
	private static T? ReadProperty<T>(
		IntPtr display,
		IntPtr window,
		IntPtr property,
		IntPtr requestedType,
		int length,
		Func<IntPtr, int, int, T?> parse)
	{
		IntPtr dataPointer = IntPtr.Zero;

		try
		{
			int status = NativeMethods.XGetWindowProperty(
				display,
				window,
				property,
				IntPtr.Zero,
				length,
				false,
				requestedType,
				out _,
				out int actualFormat,
				out IntPtr nitems,
				out _,
				out dataPointer);

			if (status != 0 || dataPointer == IntPtr.Zero)
			{
				return default;
			}

			return parse(
				dataPointer,
				actualFormat,
				(int)(long)nitems);
		}
		finally
		{
			if (dataPointer != IntPtr.Zero)
			{
				_ = NativeMethods.XFree(dataPointer);
			}
		}
	}

	/// <summary>
	/// Sends <c>_NET_ACTIVE_WINDOW</c> ClientMessage to the root window — the EWMH-standard way
	/// to ask the window manager to raise, focus, and de-iconify the target window.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Talks to the Linux desktop, which tests do not run")]
	private static bool TryActivateWindow(
		IntPtr display,
		IntPtr root,
		IntPtr window,
		IntPtr atomActiveWindow)
	{
		NativeMethods.XClientMessageEvent clientMessage = new()
		{
			type = ClientMessage,
			serial = IntPtr.Zero,
			send_event = 1,
			display = display,
			window = window,
			message_type = atomActiveWindow,
			format = 32,
			data0 = new IntPtr(NetActiveWindowSourcePager),
			data1 = IntPtr.Zero,
			data2 = IntPtr.Zero,
			data3 = IntPtr.Zero,
			data4 = IntPtr.Zero
		};

		int status = NativeMethods.XSendEvent(
			display,
			root,
			false,
			new IntPtr(EventMask),
			ref clientMessage);

		_ = NativeMethods.XRaiseWindow(display, window);

		return status != 0;
	}

	/// <summary>
	/// Invokes <c>FileManager1.ShowItems</c> through the given D-Bus command-line tool;
	/// returns whether the call completed successfully.
	/// </summary>
	private bool TryCallShowItems(string executable, string[] arguments)
	{
		try
		{
			// The call returns once the file manager accepts the request; a stuck tool is abandoned.
			return _processRunner.Run(executable, arguments, FileManager1CallTimeout) == 0;
		}
		catch
		{
			// Tool not installed or failed to launch — the caller falls back to the next transport.
			return false;
		}
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Native functions of the X11 client library, with their types.
	/// </summary>
	private static partial class NativeMethods
	{
		#region Data
		/// <summary>
		/// Name of the X11 client library.
		/// </summary>
		private const string LibX11 = "libX11.so.6";
		#endregion

		#region Methods
		/// <summary>
		/// Closes the connection to the X server.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XCloseDisplay(IntPtr display);

		/// <summary>
		/// Returns the root window of the default screen.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial IntPtr XDefaultRootWindow(IntPtr display);

		/// <summary>
		/// Sends the buffered requests to the X server.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XFlush(IntPtr display);

		/// <summary>
		/// Frees data that Xlib allocated.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XFree(IntPtr data);

		/// <summary>
		/// Reads the type, format and data of a window property.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XGetWindowProperty(
			IntPtr display,
			IntPtr window,
			IntPtr property,
			IntPtr longOffset,
			IntPtr longLength,
			[MarshalAs(UnmanagedType.Bool)] bool delete,
			IntPtr reqType,
			out IntPtr actualType,
			out int actualFormat,
			out IntPtr nitems,
			out IntPtr bytesAfter,
			out IntPtr prop);

		/// <summary>
		/// Returns the atom of the given name.
		/// </summary>
		[LibraryImport(LibX11, StringMarshalling = StringMarshalling.Custom, StringMarshallingCustomType = typeof(AnsiStringMarshaller))]
		internal static partial IntPtr XInternAtom(
			IntPtr display,
			string atomName,
			[MarshalAs(UnmanagedType.Bool)] bool onlyIfExists);

		/// <summary>
		/// Opens a connection to the X server.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial IntPtr XOpenDisplay(IntPtr displayName);

		/// <summary>
		/// Raises the window to the top of the stack.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XRaiseWindow(IntPtr display, IntPtr window);

		/// <summary>
		/// Sends an event to the window.
		/// </summary>
		[LibraryImport(LibX11)]
		internal static partial int XSendEvent(
			IntPtr display,
			IntPtr window,
			[MarshalAs(UnmanagedType.Bool)] bool propagate,
			IntPtr eventMask,
			ref XClientMessageEvent eventSend);
		#endregion

		#region Nested Types
		/// <summary>
		/// X11 <c>XClientMessageEvent</c> structure with its data as five longs.
		/// </summary>
		[StructLayout(LayoutKind.Sequential)]
		internal struct XClientMessageEvent
		{
			/// <summary>
			/// Type of the event.
			/// </summary>
			public int type;

			/// <summary>
			/// Number of the last request the server processed.
			/// </summary>
			public IntPtr serial;

			/// <summary>
			/// Whether the event came from a <c>SendEvent</c> request.
			/// </summary>
			public int send_event;

			/// <summary>
			/// Display the event was read from.
			/// </summary>
			public IntPtr display;

			/// <summary>
			/// Window the event is about.
			/// </summary>
			public IntPtr window;

			/// <summary>
			/// Atom that tells how to read the data.
			/// </summary>
			public IntPtr message_type;

			/// <summary>
			/// Size in bits of each data item.
			/// </summary>
			public int format;

			/// <summary>
			/// First data item.
			/// </summary>
			public IntPtr data0;

			/// <summary>
			/// Second data item.
			/// </summary>
			public IntPtr data1;

			/// <summary>
			/// Third data item.
			/// </summary>
			public IntPtr data2;

			/// <summary>
			/// Fourth data item.
			/// </summary>
			public IntPtr data3;

			/// <summary>
			/// Fifth data item.
			/// </summary>
			public IntPtr data4;
		}
		#endregion
	}
	#endregion
}
