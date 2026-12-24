namespace DataOrganizer.Build;

/// <summary>
/// Packages the publishing recipes make in the artifacts folder.
/// </summary>
internal enum PackageKind
{
	/// <summary>
	/// Portable application for Windows, a .zip.
	/// </summary>
	WindowsPortable,

	/// <summary>
	/// Portable application for Linux, a .tar.gz.
	/// </summary>
	LinuxPortable,

	/// <summary>
	/// Portable application for macOS, a .zip.
	/// </summary>
	MacPortable,

	/// <summary>
	/// Disk image for macOS.
	/// </summary>
	MacDmg,

	/// <summary>
	/// Installer for macOS.
	/// </summary>
	MacPkg
}
