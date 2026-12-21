using DataOrganizer.Infrastructure.AppInstance.Helpers;
using DataOrganizer.Infrastructure.AppInstance.Interfaces;
using DataOrganizer.Shared.Constants;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Abstractions;

namespace DataOrganizer.Infrastructure.AppInstance.Services;

/// <inheritdoc cref="IInstanceRegistry" />
internal sealed class InstanceRegistry : IDisposable, IInstanceRegistry
{
	#region Properties
	/// <inheritdoc />
	public int InstanceNumber { get; }
	#endregion

	#region Data
	/// <summary>
	/// Name of the directory holding the per-instance lock files.
	/// </summary>
	private const string LocksDirectoryName = ".instancelocks";

	/// <summary>
	/// Upper bound on the number of slots probed before giving up.
	/// </summary>
	private const int MaxInstances = 1024;

	/// <inheritdoc cref="IFileSystem" />
	private readonly IFileSystem _fileSystem;

	/// <summary>
	/// The exclusive lock held for the whole session; releasing it frees the slot.
	/// A field keeps the stream alive so the finalizer cannot close the handle early.
	/// </summary>
	private readonly FileSystemStream? _lock;
	#endregion

	#region Constructors
	/// <summary>
	/// Claims the lowest free instance slot for this run of the application.
	/// </summary>
	public InstanceRegistry(IFileSystem fileSystem)
	{
		_fileSystem = fileSystem;

		InstanceNumber = ClaimSlot(out _lock);
	}
	#endregion

	#region Methods
	/// <inheritdoc />
	public void Dispose() => _lock?.Dispose();
	#endregion

	#region Helpers
	/// <summary>
	/// Overwrites the lock file with the current process id for diagnostics.
	/// </summary>
	private static void WritePidMarker(FileSystemStream stream)
	{
		try
		{
			stream.SetLength(0);

			byte[] pid = TextDefaults
				.Encoding
				.GetBytes(Environment.ProcessId.ToString(CultureInfo.InvariantCulture));

			stream.Write(pid);

			// Stryker disable once Statement : the id is read early only on Unix, where the lock is advisory; the mock locks the file
			stream.Flush();
		}
		catch (Exception ex)
		{
			Trace.WriteLine(ex.ToStringDemystified());
		}
	}

	/// <summary>
	/// Claims the lowest free instance slot by holding an exclusive lock on its file.
	/// Falls back to slot 1 without a lock when the registry directory is unusable.
	/// </summary>
	private int ClaimSlot(out FileSystemStream? lockStream)
	{
		lockStream = null;

		try
		{
			string directory = Path.Combine(
				AppDataDirectory.GetPath(),
				LocksDirectoryName);

			_fileSystem
				.Directory
				.CreateDirectory(directory);

			for (int number = 1; number <= MaxInstances; number++)
			{
				string path = Path.Combine(directory, $"{number}.lock");

				try
				{
					// FileShare.None fails while a live instance holds the slot
					// (native share mode on Windows, flock on Unix).
					FileSystemStream stream = _fileSystem
						.FileStream
						.New(
							path,
							FileMode.OpenOrCreate,
							FileAccess.ReadWrite,
							FileShare.None);

					WritePidMarker(stream);

					lockStream = stream;

					return number;
				}
				catch (IOException)
				{
					// Slot held by another running instance; try the next one.
				}
			}
		}
		catch (Exception ex)
		{
			Trace.WriteLine(ex.ToStringDemystified());
		}

		return 1;
	}
	#endregion
}
