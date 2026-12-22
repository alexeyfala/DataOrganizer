using DataOrganizer.UI;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace DataOrganizer.GuardTests.TestHelpers;

/// <summary>
/// The assemblies of the application a guard looks into.
/// </summary>
internal static class AppAssemblies
{
	#region Methods
	/// <summary>
	/// Enumerates the assemblies of the application: its own assembly and the assemblies of its projects it references.
	/// </summary>
	public static Assembly[] Enumerate()
	{
		// The projects of the application share the first segment of its namespace.
		string prefix = typeof(App)
			.Namespace!
			.Split('.')[0];

		Dictionary<string, Assembly> found = [];

		Queue<Assembly> pending = new([typeof(App).Assembly]);

		while (pending.TryDequeue(out Assembly? assembly))
		{
			if (!found.TryAdd(assembly.GetName().Name!, assembly))
			{
				continue;
			}

			foreach (AssemblyName reference in assembly.GetReferencedAssemblies())
			{
				if (reference.Name!.StartsWith(prefix, StringComparison.Ordinal))
				{
					pending.Enqueue(Assembly.Load(reference));
				}
			}
		}

		return [.. found.Values];
	}

	/// <summary>
	/// Reads the file of each assembly of the application with a reader of the image of an assembly.
	/// </summary>
	public static T[] ReadImages<T>(Func<Stream, IEnumerable<T>> read) => [.. Enumerate().SelectMany(x => ReadImage(x, read))];
	#endregion

	#region Helpers
	/// <summary>
	/// Reads the file of an assembly with a reader of its image, whole before the file closes.
	/// </summary>
	private static T[] ReadImage<T>(Assembly assembly, Func<Stream, IEnumerable<T>> read)
	{
		using FileStream image = File.OpenRead(assembly.Location);

		return [.. read(image)];
	}
	#endregion
}
