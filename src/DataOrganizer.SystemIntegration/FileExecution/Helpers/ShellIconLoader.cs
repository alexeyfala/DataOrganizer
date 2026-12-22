using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using DrawingBitmap = System.Drawing.Bitmap;
using Icon = System.Drawing.Icon;
using ImageFormat = System.Drawing.Imaging.ImageFormat;

namespace DataOrganizer.SystemIntegration.FileExecution.Helpers;

/// <summary>
/// Loads the icons that the Windows shell shows for programs.
/// </summary>
[SupportedOSPlatform("windows")]
internal static partial class ShellIconLoader
{
	#region Data
	/// <summary>
	/// <c>SHGetFileInfo</c> flag: fill in the icon handle of the file.
	/// </summary>
	private const uint SHGFI_ICON = 0x000000100;

	/// <summary>
	/// <c>SHGetFileInfo</c> flag: take the large icon rather than the small one.
	/// Large is the default size, hence the zero.
	/// </summary>
	private const uint SHGFI_LARGEICON = 0x000000000;
	#endregion

	#region Methods
	/// <summary>
	/// Loads the large shell icon for <paramref name="appPath" /> as a PNG
	/// image; <c>null</c> on any failure.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Reads the Windows shell, runs only on Windows")]
	public static byte[]? TryLoad(string appPath)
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
	#endregion

	#region Nested Types
	/// <summary>
	/// Native functions of the Windows shell for the icons of files, with their types.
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
		/// Reads information about a file, such as its icon.
		/// </summary>
		[LibraryImport("shell32.dll", EntryPoint = "SHGetFileInfoW", StringMarshalling = StringMarshalling.Utf16)]
		internal static partial IntPtr SHGetFileInfo(
			string pszPath,
			uint dwFileAttributes,
			ref SHFILEINFO psfi,
			uint cbFileInfo,
			uint uFlags);
		#endregion

		#region Nested Types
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
