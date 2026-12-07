using DataOrganizer.Shared.Extensions;
using DataOrganizer.SystemIntegration.FileExecution.Dto;
using DataOrganizer.SystemIntegration.FileExecution.Interfaces;
using Microsoft.Win32;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using DrawingBitmap = System.Drawing.Bitmap;
using Icon = System.Drawing.Icon;
using ImageFormat = System.Drawing.Imaging.ImageFormat;

namespace DataOrganizer.SystemIntegration.FileExecution.Services;

/// <summary>
/// Windows-only implementation of <see cref="IAppPickerService" />. Enumerates
/// candidate applications for a file via shell32 <c>SHAssocEnumHandlers</c>, extracts
/// icons via <c>SHGetFileInfo</c>, and delegates the UI to <see cref="IAppPickerPrompt" />.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsAppPickerService : IAppPickerService
{
	#region Data
	/// <summary>
	/// Success code of a COM call, <c>S_OK</c> in the Windows headers.
	/// </summary>
	private const int HResultOk = 0;

	/// <summary>
	/// <c>SHGetFileInfo</c> flag: fill in the icon handle of the file.
	/// </summary>
	private const uint SHGFI_ICON = 0x000000100;

	/// <summary>
	/// <c>SHGetFileInfo</c> flag: take the large icon rather than the small one.
	/// Large is the default size, hence the zero.
	/// </summary>
	private const uint SHGFI_LARGEICON = 0x000000000;

	/// <inheritdoc cref="IAppPickerPrompt" />
	private readonly IAppPickerPrompt _appPickerPrompt;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <inheritdoc cref="ILogger" />
	private readonly ILogger _logger;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="WindowsAppPickerService" /> class.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	public WindowsAppPickerService(
		IAppPickerPrompt appPickerPrompt,
		IFileSystem fileSystem,
		ILogger logger)
	{
		_appPickerPrompt = appPickerPrompt;

		_fileSystem = fileSystem;

		_logger = logger;
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	public AssociatedAppInfo? CreateFromPath(string appPath)
	{
		if (string.IsNullOrEmpty(appPath))
		{
			return null;
		}

		return new()
		{
			AppName = Path.GetFileNameWithoutExtension(appPath),
			AppPath = appPath,
			IconPng = TryLoadIcon(appPath)
		};
	}

	/// <inheritdoc />
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	public async Task<AssociatedAppInfo?> PickAppAsync(string filePath, CancellationToken token = default)
	{
		string extension = Path.GetExtension(filePath);

		AssociatedAppInfo[] candidates;

		if (string.IsNullOrEmpty(extension))
		{
			candidates = EnumerateCandidates(".txt");

			if (candidates.Length == 0)
			{
				candidates = EnumerateAllApplications();
			}
		}
		else
		{
			candidates = EnumerateCandidates(extension);
		}

		if (candidates.Length == 0)
		{
			_logger.LogWarning($@"No application handlers found for ""{filePath}""; picker not shown.");

			return null;
		}

		return await _appPickerPrompt
			.PickAppAsync(candidates, token)
			.ConfigureAwait(false);
	}

	/// <summary>
	/// Extracts the executable path from a Windows registry "open command" string,
	/// handling both quoted ("C:\path\app.exe" "%1") and unquoted (app.exe %1) forms.
	/// </summary>
	internal static string? ExtractExecutablePath(string command)
	{
		string trimmed = command.Trim();

		if (trimmed.StartsWith('"', StringComparison.Ordinal))
		{
			int end = trimmed.IndexOf('"', 1, StringComparison.Ordinal);

			return end < 0 ? null : trimmed[1..end];
		}

		int space = trimmed.IndexOf(' ', StringComparison.Ordinal);

		return space < 0 ? trimmed : trimmed[..space];
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Resolves the display name of an application. <c>FriendlyAppName</c> may be a
	/// literal ("Notepad") or an indirect resource pointer
	/// ("@%SystemRoot%\system32\notepad.exe,-469"); for the latter we go through
	/// <c>SHLoadIndirectString</c>. Falls back to the registry subkey name when
	/// neither form is usable.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private static string ResolveFriendlyName(RegistryKey appKey, string subkeyName)
	{
		if (appKey.GetValue("FriendlyAppName") is not string friendly || string.IsNullOrEmpty(friendly))
		{
			return subkeyName;
		}

		if (!friendly.StartsWith('@', StringComparison.Ordinal))
		{
			return friendly;
		}

		Span<char> buffer = stackalloc char[1024];

		if (NativeMethods.SHLoadIndirectString(
			friendly,
			buffer,
			buffer.Length,
			IntPtr.Zero) != HResultOk)
		{
			return subkeyName;
		}

		int nullTerminator = buffer.IndexOf('\0');

		return new string(nullTerminator >= 0 ? buffer[..nullTerminator] : buffer);
	}

	/// <summary>
	/// Builds an <see cref="AssociatedAppInfo" /> from one <c>App Paths\&lt;exe&gt;</c>
	/// entry. The display name is the executable name without extension; the icon is
	/// loaded from the resolved exe path.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private static AssociatedAppInfo? TryBuildInfoFromAppPaths(RegistryKey appPathsKey, string subkeyName)
	{
		using RegistryKey? appKey = appPathsKey.OpenSubKey(subkeyName);

		if (appKey?.GetValue(null) is not string appPath || string.IsNullOrEmpty(appPath))
		{
			return null;
		}

		appPath = appPath.Trim('"');

		return new AssociatedAppInfo
		{
			AppName = Path.GetFileNameWithoutExtension(subkeyName),
			AppPath = appPath,
			IconPng = TryLoadIcon(appPath)
		};
	}

	/// <summary>
	/// Builds an <see cref="AssociatedAppInfo" /> from one
	/// <c>HKEY_CLASSES_ROOT\Applications\&lt;subkey&gt;</c> entry. Skips apps marked
	/// with <c>NoOpenWith</c> or missing the <c>shell\open\command</c> value.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private static AssociatedAppInfo? TryBuildInfoFromRegistry(RegistryKey appsKey, string subkeyName)
	{
		using RegistryKey? appKey = appsKey.OpenSubKey(subkeyName);

		if (appKey is null)
		{
			return null;
		}

		if (appKey
			.GetValueNames()
			.Contains("NoOpenWith", StringComparer.OrdinalIgnoreCase))
		{
			return null;
		}

		using RegistryKey? commandKey = appKey.OpenSubKey(@"shell\open\command");

		if (commandKey?.GetValue(null) is not string command || string.IsNullOrEmpty(command))
		{
			return null;
		}

		string? executablePath = ExtractExecutablePath(command);

		if (string.IsNullOrEmpty(executablePath))
		{
			return null;
		}

		return new AssociatedAppInfo
		{
			AppName = ResolveFriendlyName(appKey, subkeyName),
			AppPath = executablePath,
			IconPng = TryLoadIcon(executablePath)
		};
	}

	/// <summary>
	/// Loads the large shell icon for <paramref name="appPath" /> as a PNG
	/// image; <c>null</c> on any failure.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private static byte[]? TryLoadIcon(string appPath)
	{
		NativeMethods.SHFILEINFO info = default;

		IntPtr handle = NativeMethods.SHGetFileInfo(
			appPath,
			0,
			ref info,
			(uint)Marshal.SizeOf<NativeMethods.SHFILEINFO>(),
			SHGFI_ICON | SHGFI_LARGEICON);

		if (handle == IntPtr.Zero || info.hIcon == IntPtr.Zero)
		{
			return null;
		}

		try
		{
			using Icon icon = (Icon)Icon.FromHandle(info.hIcon).Clone();

			using DrawingBitmap gdiBitmap = icon.ToBitmap();

			using MemoryStream memoryStream = new();

			gdiBitmap.Save(memoryStream, ImageFormat.Png);

			return memoryStream.ToArray();
		}
		catch
		{
			return null;
		}
		finally
		{
			_ = NativeMethods.DestroyIcon(info.hIcon);
		}
	}

	/// <summary>
	/// Adds entries from <c>SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths</c>
	/// under <paramref name="root" /> (typically <c>Registry.LocalMachine</c> for
	/// system-wide apps and <c>Registry.CurrentUser</c> for per-user apps). Each
	/// subkey is an executable name whose <c>(Default)</c> value holds the full path.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private void AddAppPathsTo(
		List<AssociatedAppInfo> result,
		HashSet<string> seenPaths,
		RegistryKey root)
	{
		using RegistryKey? appPathsKey = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths");

		if (appPathsKey is null)
		{
			return;
		}

		foreach (string subkeyName in appPathsKey.GetSubKeyNames())
		{
			try
			{
				if (TryBuildInfoFromAppPaths(appPathsKey, subkeyName) is { } info && seenPaths.Add(info.AppPath))
				{
					result.Add(info);
				}
			}
			catch (Exception ex)
			{
				_logger.LogException(ex);
			}
		}
	}

	/// <summary>
	/// Adds entries from <c>HKEY_CLASSES_ROOT\Applications</c>, skipping apps marked
	/// with <c>NoOpenWith</c> and ones whose <see cref="AssociatedAppInfo.AppPath" />
	/// is already in <paramref name="seenPaths" />.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private void AddHkcrApplicationsTo(List<AssociatedAppInfo> result, HashSet<string> seenPaths)
	{
		using RegistryKey? appsKey = Registry
			.ClassesRoot
			.OpenSubKey("Applications");

		if (appsKey is null)
		{
			_logger.LogWarning(
				@"Registry key HKEY_CLASSES_ROOT\Applications not found; skipping this source.");

			return;
		}

		foreach (string subkeyName in appsKey.GetSubKeyNames())
		{
			try
			{
				if (TryBuildInfoFromRegistry(appsKey, subkeyName) is { } info && seenPaths.Add(info.AppPath))
				{
					result.Add(info);
				}
			}
			catch (Exception ex)
			{
				_logger.LogException(ex);
			}
		}
	}

	/// <summary>
	/// Aggregates applications from three registry sources: <c>HKCR\Applications</c>
	/// (third-party "Open with" handlers), <c>HKLM</c> and <c>HKCU</c>
	/// <c>App Paths</c> (built-in system apps like Notepad, Calc). Duplicates are
	/// removed by executable path (case-insensitive).
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private AssociatedAppInfo[] EnumerateAllApplications()
	{
		List<AssociatedAppInfo> result = [];

		HashSet<string> seenPaths = [with(StringComparer.OrdinalIgnoreCase)];

		AddHkcrApplicationsTo(result, seenPaths);

		AddAppPathsTo(result, seenPaths, Registry.LocalMachine);

		AddAppPathsTo(result, seenPaths, Registry.CurrentUser);

		return [.. result];
	}

	/// <summary>
	/// Walks <c>SHAssocEnumHandlers</c> and converts each <c>IAssocHandler</c> into an
	/// <see cref="AssociatedAppInfo" />. Bad / unreadable entries are logged and skipped
	/// so a single broken registry record does not crash the picker.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private AssociatedAppInfo[] EnumerateCandidates(
		string extension,
		NativeMethods.AssocFilter filter = NativeMethods.AssocFilter.None)
	{
		NativeMethods.IEnumAssocHandlers? enumerator = null;

		try
		{
			int hr = NativeMethods.SHAssocEnumHandlers(
				string.IsNullOrEmpty(extension) ? null : extension,
				filter,
				out enumerator);

			if (hr != HResultOk || enumerator is null)
			{
				_logger.LogWarning($"SHAssocEnumHandlers failed for extension \"{extension}\" with HRESULT 0x{hr:X8}.");

				return [];
			}

			List<AssociatedAppInfo> result = [];

			NativeMethods.IAssocHandler[] buffer = new NativeMethods.IAssocHandler[1];

			while (enumerator.Next(1, buffer, out int fetched) == HResultOk && fetched == 1)
			{
				NativeMethods.IAssocHandler handler = buffer[0];

				try
				{
					if (TryBuildInfo(handler) is { } info)
					{
						result.Add(info);
					}
				}
				catch (Exception ex)
				{
					_logger.LogException(ex);
				}
				finally
				{
					Marshal.ReleaseComObject(handler);
				}
			}

			return [.. result];
		}
		finally
		{
			if (enumerator is not null)
			{
				Marshal.ReleaseComObject(enumerator);
			}
		}
	}

	/// <summary>
	/// Reads display name, executable path and icon from a single <see cref="NativeMethods.IAssocHandler" />; <c>null</c>
	/// when the handler names no program file to start, as a packaged app does by giving its display name instead.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows registry and shell, runs only on Windows")]
	private AssociatedAppInfo? TryBuildInfo(NativeMethods.IAssocHandler handler)
	{
		int hr = handler.GetName(out string? appPath);

		if (hr != HResultOk || string.IsNullOrEmpty(appPath))
		{
			return null;
		}

		hr = handler.GetUIName(out string? uiName);

		if (hr != HResultOk || string.IsNullOrEmpty(uiName))
		{
			uiName = Path.GetFileNameWithoutExtension(appPath);
		}

		if (!_fileSystem
			.File
			.Exists(appPath))
		{
			_logger.LogDebug($@"Application ""{uiName}"" is not offered: it names no program file to start");

			return null;
		}

		return new AssociatedAppInfo
		{
			AppName = uiName,
			AppPath = appPath,
			IconPng = TryLoadIcon(appPath)
		};
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Native functions of the Windows shell for the handlers and icons of files, with their types.
	/// </summary>
	private static partial class NativeMethods
	{
		#region Methods
		/// <summary>
		/// Destroys an icon and frees the memory it takes.
		/// </summary>
		[LibraryImport("user32.dll")]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static partial bool DestroyIcon(IntPtr hIcon);

		/// <summary>
		/// Enumerates the handlers registered for a file type. Stays <c>[DllImport]</c>: only the
		/// built-in marshaller builds the wrapper for an <c>out</c> parameter of a <c>[ComImport]</c>
		/// interface, so <c>[LibraryImport]</c> needs <see cref="IAssocHandler" /> converted first.
		/// </summary>
		[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
		internal static extern int SHAssocEnumHandlers(
			[MarshalAs(UnmanagedType.LPWStr)] string? pszExtra,
			AssocFilter afFilter,
			[MarshalAs(UnmanagedType.Interface)] out IEnumAssocHandlers? ppEnumHandler);

		/// <summary>
		/// Reads information about a file, such as its icon.
		/// </summary>
		[LibraryImport("shell32.dll", EntryPoint = "SHGetFileInfoW", StringMarshalling = StringMarshalling.Utf16)]
		internal static partial IntPtr SHGetFileInfo(
			string pszPath,
			uint dwFileAttributes,
			ref SHFILEINFO psfi,
			uint cbFileInfo,
			uint uFlags);

		/// <summary>
		/// Resolves an indirect string, such as a reference to a string resource, into its text.
		/// </summary>
		[LibraryImport("shlwapi.dll", EntryPoint = "SHLoadIndirectString", StringMarshalling = StringMarshalling.Utf16)]
		internal static partial int SHLoadIndirectString(
			string pszSource,
			Span<char> pszOutBuf,
			int cchOutBuf,
			IntPtr ppvReserved);
		#endregion

		#region Nested Types
		/// <summary>
		/// Filter flags for <see cref="SHAssocEnumHandlers" />.
		/// </summary>
		internal enum AssocFilter
		{
			/// <summary>
			/// All handlers registered for the file type.
			/// </summary>
			None = 0,

			/// <summary>
			/// Only the handlers recommended for the file type.
			/// </summary>
			Recommended = 1
		}

		/// <summary>
		/// COM interface <c>IAssocHandler</c> — minimal binding (display name, executable
		/// path; remaining methods are present only to preserve the v-table slot order).
		/// </summary>
		/// <remarks>
		/// SYSLIB1096 proposes <c>[GeneratedComInterface]</c> here and on <see cref="IEnumAssocHandlers" />.
		/// Both stay on built-in COM: the switch drags <see cref="SHAssocEnumHandlers" /> onto
		/// <c>ComInterfaceMarshaller</c>, needs per-element marshalling for the array of
		/// <see cref="IEnumAssocHandlers.Next" />, and replaces every <c>Marshal.ReleaseComObject</c>,
		/// which ComWrappers objects reject. It pays off only once <c>WindowsExplorerManager</c>
		/// leaves built-in COM too.
		/// </remarks>
		[ComImport]
		[Guid("F04061AC-1659-4A3F-A954-775AA57FC083")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		internal interface IAssocHandler
		{
			/// <summary>
			/// Returns the full path of the program file of the handler.
			/// </summary>
			[PreserveSig]
			int GetName([MarshalAs(UnmanagedType.LPWStr)] out string? ppsz);

			/// <summary>
			/// Returns the display name of the handler.
			/// </summary>
			[PreserveSig]
			int GetUIName([MarshalAs(UnmanagedType.LPWStr)] out string? ppsz);

			/// <summary>
			/// Returns the path of the file that holds the icon of the handler and the index of the icon in it.
			/// </summary>
			[PreserveSig]
			int GetIconLocation(
				[MarshalAs(UnmanagedType.LPWStr)] out string? ppszPath,
				out int pIndex);

			/// <summary>
			/// Tells whether the handler is recommended for the file type.
			/// </summary>
			[PreserveSig]
			int IsRecommended();

			/// <summary>
			/// Makes the handler the default one for the file type.
			/// </summary>
			[PreserveSig]
			int MakeDefault([MarshalAs(UnmanagedType.LPWStr)] string pszDescription);

			/// <summary>
			/// Opens the items of a data object with the handler.
			/// </summary>
			[PreserveSig]
			int Invoke(IntPtr pdo);

			/// <summary>
			/// Creates an invoker that opens the items of a data object with the handler.
			/// </summary>
			[PreserveSig]
			int CreateInvoker(IntPtr pdo, out IntPtr ppInvoker);
		}

		/// <summary>
		/// COM interface <c>IEnumAssocHandlers</c> — minimal binding (only the
		/// <c>Next</c> method is used).
		/// </summary>
		/// <remarks>
		/// Stays on built-in COM for the reason spelled out in <see cref="IAssocHandler" />.
		/// </remarks>
		[ComImport]
		[Guid("973810AE-9599-4B88-9E4D-6EE98C9552DA")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		internal interface IEnumAssocHandlers
		{
			/// <summary>
			/// Fetches the next handlers of the enumeration.
			/// </summary>
			[PreserveSig]
			int Next(
				int celt,
				[Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] IAssocHandler[] rgelt,
				out int pceltFetched);
		}

		/// <summary>
		/// Blittable mirror of the native <c>SHFILEINFOW</c> struct; string fields use
		/// <c>fixed char[N]</c> buffers.
		/// </summary>
		[StructLayout(LayoutKind.Sequential)]
		internal unsafe struct SHFILEINFO
		{
			/// <summary>
			/// Handle of the icon of the file.
			/// </summary>
			public IntPtr hIcon;

			/// <summary>
			/// Index of the icon in the system image list.
			/// </summary>
			public int iIcon;

			/// <summary>
			/// Attributes of the file.
			/// </summary>
			public uint dwAttributes;

			/// <summary>
			/// Display name of the file.
			/// </summary>
			public fixed char szDisplayName[260];

			/// <summary>
			/// Description of the type of the file.
			/// </summary>
			public fixed char szTypeName[80];
		}
		#endregion
	}
	#endregion
}
