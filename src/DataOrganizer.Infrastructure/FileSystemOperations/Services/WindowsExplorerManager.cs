using DataOrganizer.Infrastructure.FileSystemOperations.Interfaces;
using DataOrganizer.Shared.Common;
using DataOrganizer.Shared.Interfaces;
using Interop.UIAutomationClient;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace DataOrganizer.Infrastructure.FileSystemOperations.Services;

/// <summary>
/// Brings an already opened Explorer window to the front through Shell COM automation
/// and reveals files through the "/select," switch.
/// </summary>
[SupportedOSPlatform("windows")]
[ExcludeFromCodeCoverage(Justification = "Drives Explorer through Shell COM, runs only on Windows")]
public sealed partial class WindowsExplorerManager : IExplorerManager
{
	#region Data
	/// <inheritdoc cref="IProcessLauncher" />
	private readonly IProcessLauncher _processLauncher;
	#endregion

	#region Constructors
	/// <summary>
	/// Initializes a new instance of the <see cref="WindowsExplorerManager" /> class.
	/// </summary>
	public WindowsExplorerManager(IProcessLauncher processLauncher) => _processLauncher = processLauncher;
	#endregion

	#region Methods
	/// <inheritdoc />
	public bool TryForegroundFolder(string folderPath, string? selectItemPath = null)
	{
		const char separator = '\\';

		folderPath = Path
			.GetFullPath(folderPath)
			.TrimEnd(separator);

		// ShellWindows CLSID: 9BA05972-F6A8-11CF-A442-00A0C90A8F39
		if (Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")) is not { } shellWindowsType)
		{
			return false;
		}

		dynamic? shellWindows = Activator.CreateInstance(shellWindowsType);

		if (shellWindows is null)
		{
			return false;
		}

		try
		{
			int count = shellWindows.Count;

			for (int i = 0; i < count; i++)
			{
				dynamic? window;

				try
				{
					window = shellWindows.Item(i);
				}
				catch
				{
					continue;
				}

				if (window is null)
				{
					continue;
				}

				try
				{
					string fileName = Path.GetFileNameWithoutExtension(window.FullName);

					if (!fileName.Equals("explorer", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}

					if (window.LocationURL is not string url || string.IsNullOrEmpty(url))
					{
						continue;
					}

					string path = new Uri(url)
						.LocalPath
						.TrimEnd(separator);

					if (string.Equals(
						path,
						folderPath,
						StringComparison.OrdinalIgnoreCase))
					{
						IntPtr hwnd = (int)window.HWND;

						if (NativeMethods.IsIconic(hwnd))
						{
							NativeMethods.ShowWindow(hwnd, NativeMethods.SW_RESTORE);
						}

						ForceForeground(hwnd);

						TrySwitchToTab(hwnd, folderPath);

						if (selectItemPath is not null)
						{
							TrySelectItem(window, selectItemPath);
						}

						return true;
					}
				}
				catch
				{
				}
			}
		}
		finally
		{
			Marshal.ReleaseComObject(shellWindows);
		}

		return false;
	}

	/// <inheritdoc />
	public bool TryRevealFile(string filePath)
	{
		try
		{
			_processLauncher.StartProcess(PlatformInfo.FileOpener, ["/select,", filePath]);

			return true;
		}
		catch
		{
			// Explorer is missing or refused to start — the caller falls back to the folder.
			return false;
		}
	}
	#endregion

	#region Helpers
	/// <summary>
	/// Brings the window to the front.
	/// <see cref="NativeMethods.SetForegroundWindow" /> only works if the calling thread is - foreground.
	/// Trick: temporarily bind your thread to the thread of the current foreground window.
	/// </summary>
	private static void ForceForeground(IntPtr hwnd)
	{
		IntPtr foreground = NativeMethods.GetForegroundWindow();

		uint foregroundThread = NativeMethods.GetWindowThreadProcessId(foreground, out _);

		uint currentThread = NativeMethods.GetCurrentThreadId();

		if (foregroundThread != currentThread)
		{
			NativeMethods.AttachThreadInput(currentThread, foregroundThread, true);

			NativeMethods.SetForegroundWindow(hwnd);

			NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);

			NativeMethods.AttachThreadInput(currentThread, foregroundThread, false);
		}
		else
		{
			NativeMethods.SetForegroundWindow(hwnd);

			NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOW);
		}
	}

	/// <summary>
	/// Selects the specified item inside the active tab of the Explorer window.
	/// </summary>
	private static void TrySelectItem(dynamic window, string itemPath)
	{
		try
		{
			dynamic? document = window.Document;

			if (document is null)
			{
				return;
			}

			string fileName = Path.GetFileName(itemPath);

			dynamic? folderItem = document
				.Folder?
				.ParseName(fileName);

			if (folderItem is null)
			{
				return;
			}

			document.SelectItem(folderItem, NativeMethods.SVSI_SELECT_ITEM);
		}
		catch
		{
			// Shell automation failed — not critical, folder is already in foreground
		}
	}

	/// <summary>
	/// Switches tabs via UI Automation (Windows 11).
	/// </summary>
	private static void TrySwitchToTab(IntPtr hwnd, string folderPath)
	{
		try
		{
			CUIAutomation automation = new();

			IUIAutomationElement element = automation.ElementFromHandle(hwnd);

			// UIA_ControlTypePropertyId = 30003, UIA_TabItemControlTypeId = 50019
			IUIAutomationCondition tabCondition = automation.CreatePropertyCondition(30003, 50019);

			IUIAutomationElementArray tabs = element.FindAll(TreeScope.TreeScope_Descendants, tabCondition);

			string folderName = Path.GetFileName(folderPath);

			for (int i = 0; i < tabs.Length; i++)
			{
				IUIAutomationElement tab = tabs.GetElement(i);

				if (string.Equals(tab.CurrentName, folderName, StringComparison.OrdinalIgnoreCase))
				{
					// SelectionItemPattern ID = 10010
					try
					{
						IUIAutomationSelectionItemPattern selectionPattern = (IUIAutomationSelectionItemPattern)tab.GetCurrentPattern(10010);

						selectionPattern.Select();
					}
					catch
					{
						// Fallback: InvokePattern ID = 10000
						try
						{
							IUIAutomationInvokePattern invokePattern = (IUIAutomationInvokePattern)tab.GetCurrentPattern(10000);

							invokePattern.Invoke();
						}
						catch
						{
						}
					}

					break;
				}
			}
		}
		catch
		{
			// UI Automation failed — not critical, window is already in foreground
		}
	}
	#endregion

	#region Nested Types
	/// <summary>
	/// Native functions of Windows for windows and threads, with their constants.
	/// </summary>
	private static partial class NativeMethods
	{
		#region Data
		/// <summary>
		/// Shell view flags that select an item, deselect the others, scroll it into view and focus it.
		/// </summary>
		internal const int SVSI_SELECT_ITEM = 0x001D;

		/// <summary>
		/// <c>ShowWindow</c> command that restores a minimized or maximized window.
		/// </summary>
		internal const int SW_RESTORE = 9;

		/// <summary>
		/// <c>ShowWindow</c> command that shows a window in its current size and position.
		/// </summary>
		internal const int SW_SHOW = 5;

		/// <summary>
		/// Name of the Windows kernel library.
		/// </summary>
		private const string Kernel32Dll = "kernel32.dll";

		/// <summary>
		/// Name of the Windows user interface library.
		/// </summary>
		private const string User32Dll = "user32.dll";
		#endregion

		#region Methods
		/// <summary>
		/// Attaches or detaches the input of one thread to that of another.
		/// </summary>
		[LibraryImport(User32Dll)]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static partial bool AttachThreadInput(
			uint idAttach,
			uint idAttachTo,
			[MarshalAs(UnmanagedType.Bool)] bool fAttach);

		/// <summary>
		/// Returns the id of the calling thread.
		/// </summary>
		[LibraryImport(Kernel32Dll)]
		internal static partial uint GetCurrentThreadId();

		/// <summary>
		/// Returns the handle of the foreground window.
		/// </summary>
		[LibraryImport(User32Dll)]
		internal static partial IntPtr GetForegroundWindow();

		/// <summary>
		/// Returns the id of the thread that created the window and the id of its process.
		/// </summary>
		[LibraryImport(User32Dll)]
		internal static partial uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

		/// <summary>
		/// Tells whether the window is minimized.
		/// </summary>
		[LibraryImport(User32Dll)]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static partial bool IsIconic(IntPtr hWnd);

		/// <summary>
		/// Brings the window to the foreground and activates it.
		/// </summary>
		[LibraryImport(User32Dll)]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static partial bool SetForegroundWindow(IntPtr hWnd);

		/// <summary>
		/// Sets the show state of the window.
		/// </summary>
		[LibraryImport(User32Dll)]
		[return: MarshalAs(UnmanagedType.Bool)]
		internal static partial bool ShowWindow(IntPtr hWnd, int nCmdShow);
		#endregion
	}
	#endregion
}
