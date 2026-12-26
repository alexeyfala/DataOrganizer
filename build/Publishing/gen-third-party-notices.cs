// Pairs with Publish.md.

#:package System.CommandLine
#:include ../Shared/BuildProperties.cs
#:include ../Shared/RepositoryPaths.cs

// The grammar manifests are resources of an assembly that the program loads, which the Native AOT analysis flags (IL2026).
#:property PublishAot=false

using DataOrganizer.Build;
using System.CommandLine;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

RootCommand command =
[
	with(
		"Writes the third-party notices of the application from the packages that the restore of the desktop host " +
		"resolved, without those referenced with private assets, such as analyzers, and from the grammars that " +
		"TextMateSharp.Grammars bundles. Run dotnet restore first.")
];

command.SetAction(static _ => WriteNotices());

return command.Parse(args).Invoke();

static int WriteNotices()
{
	string assetsPath = Path.Combine(RepositoryPaths.Root, "src", "DataOrganizer.Desktop", "obj", "project.assets.json");

	if (!File.Exists(assetsPath))
	{
		Console.Error.WriteLine($"{assetsPath} does not exist: run dotnet restore first.");

		return 1;
	}

	using JsonDocument assets = JsonDocument.Parse(File.ReadAllText(assetsPath));

	PackageFolders folders = AssetsFile.ReadPackageFolders(assets.RootElement);

	PackageIdentity[] shipped = [.. AssetsFile.ReadShippedPackages(assets.RootElement)];

	PackageComponent[] packages = [.. shipped.Select(x => PackageMetadata.Describe(x, folders.Find(x)))];

	string[] problems = [.. BundledComponents.FindStale(shipped), .. PackageMetadata.FindUnlicensed(packages)];

	if (problems.Length > 0)
	{
		foreach (string problem in problems)
		{
			Console.Error.WriteLine(problem);
		}

		return 1;
	}

	ILookup<string, PackageComponent> licenses = packages.ToLookup(static x => x.License, StringComparer.OrdinalIgnoreCase);

	NoticesDocument document = new();

	document.AddIntroduction(BuildProperties.Read("AppDisplayName"), RepositoryPaths.ProgramPath);

	foreach (BundledComponent component in BundledComponents.All)
	{
		document.AddBundledComponent(component);
	}

	PackageIdentity? grammarsPackage = shipped.FirstOrDefault(static x => x.Id.Equals(GrammarManifests.PackageId, StringComparison.OrdinalIgnoreCase));

	if (grammarsPackage is not null)
	{
		string folder = folders.Find(grammarsPackage)
			?? throw new DirectoryNotFoundException($"No package folder holds {grammarsPackage.Id} {grammarsPackage.Version}.");

		GrammarComponent[] grammars = [.. GrammarManifests.Read(folder)];

		if (grammars.Length > 0)
		{
			document.AddGrammars(grammarsPackage.Version, grammars);
		}
	}

	foreach (LicenseSection section in LicenseTexts.Arrange([.. licenses.Select(static x => x.Key)], BuildProperties.Read("License")))
	{
		document.AddLicense(section, licenses[section.License]);
	}

	document.AddNotes();

	string output = Path.Combine(RepositoryPaths.Root, "THIRD-PARTY-NOTICES.txt");

	File.WriteAllText(output, document.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

	Console.WriteLine($"Wrote {output}");

	Console.WriteLine($"Components: {packages.Length}");

	foreach (IGrouping<string, PackageComponent> license in licenses.OrderBy(static x => x.Key, StringComparer.OrdinalIgnoreCase))
	{
		Console.WriteLine($"  {license.Key,-16} {license.Count()}");
	}

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Reads the restore of a project from its project.assets.json.
	/// </summary>
	internal static class AssetsFile
	{
		#region Methods
		/// <summary>
		/// Reads the folders the restore took the packages from, or the global packages folder of the user when the
		/// file names none.
		/// </summary>
		public static PackageFolders ReadPackageFolders(JsonElement assets)
		{
			string[] roots = assets.TryGetProperty("packageFolders", out JsonElement folders)
				? [.. folders.EnumerateObject().Select(static x => x.Name)]
				: [];

			return new PackageFolders(roots.Length > 0 ? roots : [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages")]);
		}

		/// <summary>
		/// Reads every package of the resolved graph that ships with the project, each once.
		/// </summary>
		public static IEnumerable<PackageIdentity> ReadShippedPackages(JsonElement assets)
		{
			// A reference with PrivateAssets, such as an analyzer, carries suppressParent and stays out of the output.
			HashSet<string> privateIds =
			[
				with(StringComparer.OrdinalIgnoreCase),
				.. assets
					.GetProperty("project")
					.GetProperty("frameworks")
					.EnumerateObject()
					.Where(static x => x.Value.TryGetProperty("dependencies", out _))
					.SelectMany(static x => x.Value.GetProperty("dependencies").EnumerateObject())
					.Where(static x => x.Value.TryGetProperty("suppressParent", out _))
					.Select(static x => x.Name)
			];

			// A library of a target is keyed by its id and version, such as Avalonia/12.0.0.
			return assets
				.GetProperty("targets")
				.EnumerateObject()
				.SelectMany(static x => x.Value.EnumerateObject())
				.Where(static x => x.Value.GetProperty("type").GetString() == "package")
				.Select(static x => x.Name)
				.Distinct(StringComparer.OrdinalIgnoreCase)
				.Select(static x => x.Split('/'))
				.Where(x => !privateIds.Contains(x[0]))
				.Select(static x => new PackageIdentity(x[0], x[1]));
		}
		#endregion
	}

	/// <summary>
	/// A component built into a package, whose section and version the notices give by hand, with the version of the
	/// package it was checked against.
	/// </summary>
	internal sealed record BundledComponent
	{
		#region Properties
		/// <summary>
		/// Version of the package that the version of the component was read from.
		/// </summary>
		public required string CheckedPackageVersion { get; init; }

		/// <summary>
		/// Name of the component.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// Text of the section of the component.
		/// </summary>
		public required string Notice { get; init; }

		/// <summary>
		/// Id of the package that builds the component in.
		/// </summary>
		public required string PackageId { get; init; }

		/// <summary>
		/// Where a release of the package gives the version of the component.
		/// </summary>
		public required string Source { get; init; }

		/// <summary>
		/// Title of the section of the component.
		/// </summary>
		public required string Title { get; init; }

		/// <summary>
		/// Version of the component.
		/// </summary>
		public required string Version { get; init; }
		#endregion
	}

	/// <summary>
	/// The components built into packages, which the dependency graph does not list, and the check of their versions
	/// against the resolved packages.
	/// </summary>
	internal static class BundledComponents
	{
		#region Data
		/// <summary>
		/// The components, in the order of their sections in the notices.
		/// </summary>
		public static readonly IReadOnlyList<BundledComponent> All =
		[
			new()
			{
				CheckedPackageVersion = "8.0.3",
				Name = "libuiohook",
				Notice = $"""
					  * libuiohook {LibuiohookVersion}
					      Copyright (c) 2006-2023 Alexander Barker.
					      https://github.com/TolikPylypchuk/libuiohook/tree/{LibuiohookVersion}

					libuiohook is a native C library that provides the global keyboard/mouse
					hooks used by this application. It is distributed as a native binary bundled
					inside the SharpHook NuGet package and is loaded dynamically at runtime (via
					P/Invoke): uiohook.dll on Windows, libuiohook.dylib on macOS, and on Linux a
					loader (libuiohook.so) with three backends (libuiohook-xrecord.so,
					libuiohook-x11.so and libuiohook-wayland.so).

					This component is licensed under the GNU Lesser General Public License,
					version 3.0 or later. In accordance with the LGPL, the native library is
					linked dynamically and may be replaced by the end user with a compatible
					version of their own. The full text of the LGPL v3.0 and the GNU GPL v3.0
					(which the LGPL incorporates by reference) is available at:

					    https://www.gnu.org/licenses/lgpl-3.0.txt
					    https://www.gnu.org/licenses/gpl-3.0.txt

					The corresponding source code for libuiohook is available from the fork
					listed above, which is the source of the binaries bundled with SharpHook.
					""",
				PackageId = "SharpHook",
				Source = "the tag of the libuiohook fork at the commit that the libuiohook submodule of the SharpHook release points to",
				Title = "GNU Lesser General Public License, version 3.0 or later (LGPL-3.0-or-later)",
				Version = LibuiohookVersion
			},
			new()
			{
				CheckedPackageVersion = "0.7.2",
				Name = "Oniguruma",
				Notice = $"""
					  * Oniguruma {OnigurumaVersion}
					      Copyright (c) 2002-2021 K.Kosako <kkosako0@gmail.com>
					      https://github.com/kkos/oniguruma/tree/v{OnigurumaVersion}

					Oniguruma is a C library of regular expressions. The syntax highlighting runs
					on GregsEx, a managed implementation of the Oniguruma regular expressions,
					whose assembly (GregsEx.dll) contains Unicode tables generated from the data
					files of Oniguruma. No Oniguruma code or native library is shipped.

					This component is licensed under the BSD 2-Clause License:

					{LicenseTexts.Bsd2}
					""",
				PackageId = "GregsEx",
				Source = "the third-party notices in the licenses folder of the GregsEx package",
				Title = "BSD 2-Clause License (BSD-2-Clause)",
				Version = OnigurumaVersion
			}
		];

		/// <summary>
		/// Version of libuiohook, which ships inside SharpHook.
		/// </summary>
		private const string LibuiohookVersion = "2.0.3";

		/// <summary>
		/// Version of Oniguruma, whose data GregsEx builds into its own assembly.
		/// </summary>
		private const string OnigurumaVersion = "6.9.10";
		#endregion

		#region Methods
		/// <summary>
		/// Describes each component whose package the restore resolved in another version than the one the component
		/// was checked against, or did not resolve; empty when every version still holds.
		/// </summary>
		public static IEnumerable<string> FindStale(IReadOnlyList<PackageIdentity> shipped)
		{
			foreach (BundledComponent component in All)
			{
				string? resolved = shipped.FirstOrDefault(x => x.Id.Equals(component.PackageId, StringComparison.OrdinalIgnoreCase))?.Version;

				if (string.Equals(resolved, component.CheckedPackageVersion, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				string found = resolved is null ? $"no {component.PackageId}" : $"{component.PackageId} {resolved}";

				yield return $"{component.Name} {component.Version} was checked against {component.PackageId} " +
					$"{component.CheckedPackageVersion}, but the restore resolved {found}. Read the version of {component.Name} " +
					$"from {component.Source}, then update it and the checked version of {component.PackageId} in the generator.";
			}
		}
		#endregion
	}

	/// <summary>
	/// A grammar that TextMateSharp.Grammars bundles, as its component manifest describes it.
	/// </summary>
	internal sealed record GrammarComponent
	{
		#region Properties
		/// <summary>
		/// License of the grammar.
		/// </summary>
		public required string License { get; init; }

		/// <summary>
		/// Text of the license that the project gives with the grammar, one line per LF; empty when it gives none.
		/// </summary>
		public required string LicenseDetail { get; init; }

		/// <summary>
		/// Name of the project the grammar comes from.
		/// </summary>
		public required string Name { get; init; }

		/// <summary>
		/// Address of the project, without a slash at the end.
		/// </summary>
		public required string Url { get; init; }

		/// <summary>
		/// Version of the project, empty when the manifest gives none.
		/// </summary>
		public required string Version { get; init; }
		#endregion
	}

	/// <summary>
	/// Reads the grammars of TextMateSharp.Grammars from the component manifests that its assembly embeds.
	/// </summary>
	/// <remarks>
	/// Visual Studio Code keeps a component manifest next to each grammar, and the package embeds these manifests as
	/// resources, so the upstream projects are read from there.
	/// </remarks>
	internal static class GrammarManifests
	{
		#region Data
		/// <summary>
		/// Id of the package that bundles the grammars.
		/// </summary>
		public const string PackageId = "TextMateSharp.Grammars";

		/// <summary>
		/// File name of the assembly that embeds the manifests.
		/// </summary>
		private const string AssemblyFileName = "TextMateSharp.Grammars.dll";

		/// <summary>
		/// End of the names of the resources that hold the manifests.
		/// </summary>
		private const string ManifestSuffix = ".cgmanifest.json";
		#endregion

		#region Methods
		/// <summary>
		/// Reads the grammars of the package in a folder, each once and sorted by name.
		/// </summary>
		/// <exception cref="FileNotFoundException">The package holds no assembly of the grammars.</exception>
		public static IEnumerable<GrammarComponent> Read(string packageFolder)
		{
			string path = Directory
				.EnumerateFiles(Path.Combine(packageFolder, "lib"), AssemblyFileName, SearchOption.AllDirectories)
				.Order(StringComparer.Ordinal)
				.FirstOrDefault()
				?? throw new FileNotFoundException($"{packageFolder} holds no {AssemblyFileName}.");

			Assembly assembly = Assembly.LoadFile(path);

			// A grammar that several languages include is listed once.
			return assembly
				.GetManifestResourceNames()
				.Where(static x => x.EndsWith(ManifestSuffix, StringComparison.OrdinalIgnoreCase))
				.Order(StringComparer.Ordinal)
				.SelectMany(x => ReadManifest(assembly, x))
				.DistinctBy(static x => x.Name, StringComparer.OrdinalIgnoreCase)
				.OrderBy(static x => x.Name, StringComparer.OrdinalIgnoreCase);
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Describes the grammar of one registration of a manifest.
		/// </summary>
		private static GrammarComponent Describe(JsonElement registration)
		{
			JsonElement component = registration.GetProperty("component");

			bool isGit = component.TryGetProperty("git", out JsonElement git);

			JsonElement source = isGit ? git : component.GetProperty("other");

			string license = ReadText(registration, "license");

			string detail = registration.TryGetProperty("licenseDetail", out JsonElement lines)
				? string.Join('\n', lines.EnumerateArray().Select(static x => x.ToString()))
				: string.Empty;

			return new GrammarComponent
			{
				// Visual Studio Code names the Apache License 2.0 Apache2.
				License = license.Equals("Apache2", StringComparison.OrdinalIgnoreCase) ? "Apache-2.0" : license,
				LicenseDetail = detail,
				Name = ReadText(source, "name"),
				Url = ReadText(source, isGit ? "repositoryUrl" : "downloadUrl").Trim().TrimEnd('/'),
				Version = ReadText(registration, "version")
			};
		}

		/// <summary>
		/// Reads the grammars that one manifest registers.
		/// </summary>
		private static IEnumerable<GrammarComponent> ReadManifest(Assembly assembly, string resourceName)
		{
			using Stream stream = assembly.GetManifestResourceStream(resourceName)!;

			using JsonDocument manifest = JsonDocument.Parse(stream);

			foreach (JsonElement registration in manifest.RootElement.GetProperty("registrations").EnumerateArray())
			{
				yield return Describe(registration);
			}
		}

		/// <summary>
		/// Reads a property of an object as text, empty when the object has no such property.
		/// </summary>
		private static string ReadText(JsonElement element, string name)
		{
			return element.TryGetProperty(name, out JsonElement value) ? value.ToString() : string.Empty;
		}
		#endregion
	}

	/// <summary>
	/// A section of the notices that a license of packages takes.
	/// </summary>
	internal sealed record LicenseSection
	{
		#region Properties
		/// <summary>
		/// Text under the list of packages: the license or where to read it.
		/// </summary>
		public required string Body { get; init; }

		/// <summary>
		/// SPDX expression of the license.
		/// </summary>
		public required string License { get; init; }

		/// <summary>
		/// Title of the section.
		/// </summary>
		public required string Title { get; init; }
		#endregion
	}

	/// <summary>
	/// The license texts that the notices quote, and the sections of the licenses of packages.
	/// </summary>
	internal static class LicenseTexts
	{
		#region Data
		/// <summary>
		/// Text of the BSD 2-Clause License, indented as the notices quote it.
		/// </summary>
		public const string Bsd2 = """
			    Redistribution and use in source and binary forms, with or without
			    modification, are permitted provided that the following conditions
			    are met:
			    1. Redistributions of source code must retain the above copyright
			       notice, this list of conditions and the following disclaimer.
			    2. Redistributions in binary form must reproduce the above copyright
			       notice, this list of conditions and the following disclaimer in the
			       documentation and/or other materials provided with the distribution.

			    THIS SOFTWARE IS PROVIDED BY THE AUTHOR AND CONTRIBUTORS ``AS IS'' AND
			    ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
			    IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
			    ARE DISCLAIMED.  IN NO EVENT SHALL THE AUTHOR OR CONTRIBUTORS BE LIABLE
			    FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
			    DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS
			    OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION)
			    HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT
			    LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY
			    OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF
			    SUCH DAMAGE.
			""";

		/// <summary>
		/// Text of the BSD 3-Clause License, indented as the notices quote it.
		/// </summary>
		private const string Bsd3 = """
			    Redistribution and use in source and binary forms, with or without
			    modification, are permitted provided that the following conditions are met:

			      * Redistributions of source code must retain the above copyright notice,
			        this list of conditions and the following disclaimer.
			      * Redistributions in binary form must reproduce the above copyright
			        notice, this list of conditions and the following disclaimer in the
			        documentation and/or other materials provided with the distribution.
			      * Neither the name of the copyright holder nor the names of its
			        contributors may be used to endorse or promote products derived from
			        this software without specific prior written permission.

			    THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
			    AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
			    IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
			    ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE
			    LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
			    CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
			    SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
			    INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
			    CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
			    ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF THE
			    POSSIBILITY OF SUCH DAMAGE.
			""";

		/// <summary>
		/// Text of the ISC License, indented as the notices quote it.
		/// </summary>
		private const string Isc = """
			    Permission to use, copy, modify, and/or distribute this software for any
			    purpose with or without fee is hereby granted, provided that the above
			    copyright notice and this permission notice appear in all copies.

			    THE SOFTWARE IS PROVIDED "AS IS" AND THE AUTHOR DISCLAIMS ALL WARRANTIES
			    WITH REGARD TO THIS SOFTWARE INCLUDING ALL IMPLIED WARRANTIES OF
			    MERCHANTABILITY AND FITNESS. IN NO EVENT SHALL THE AUTHOR BE LIABLE FOR
			    ANY SPECIAL, DIRECT, INDIRECT, OR CONSEQUENTIAL DAMAGES OR ANY DAMAGES
			    WHATSOEVER RESULTING FROM LOSS OF USE, DATA OR PROFITS, WHETHER IN AN
			    ACTION OF CONTRACT, NEGLIGENCE OR OTHER TORTIOUS ACTION, ARISING OUT OF OR
			    IN CONNECTION WITH THE USE OR PERFORMANCE OF THIS SOFTWARE.
			""";

		/// <summary>
		/// Text of the MIT License, indented as the notices quote it.
		/// </summary>
		private const string Mit = """
			    Permission is hereby granted, free of charge, to any person obtaining a
			    copy of this software and associated documentation files (the "Software"),
			    to deal in the Software without restriction, including without limitation
			    the rights to use, copy, modify, merge, publish, distribute, sublicense,
			    and/or sell copies of the Software, and to permit persons to whom the
			    Software is furnished to do so, subject to the following conditions:

			    The above copyright notice and this permission notice shall be included in
			    all copies or substantial portions of the Software.

			    THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
			    IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
			    FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
			    AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
			    LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
			    FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
			    DEALINGS IN THE SOFTWARE.
			""";
		#endregion

		#region Methods
		/// <summary>
		/// Arranges the sections of licenses: those the notices quote come first, in the order of their list, then the
		/// others by name.
		/// </summary>
		/// <param name="licenses">SPDX expressions of the licenses, which match without regard to case.</param>
		/// <param name="appLicense">License of the application.</param>
		public static IEnumerable<LicenseSection> Arrange(IReadOnlyList<string> licenses, string appLicense)
		{
			LicenseSection[] quoted = [.. ListQuoted(appLicense)];

			return
			[
				.. quoted.Where(x => licenses.Contains(x.License, StringComparer.OrdinalIgnoreCase)),
				.. licenses
					.Except(quoted.Select(static x => x.License), StringComparer.OrdinalIgnoreCase)
					.Order(StringComparer.OrdinalIgnoreCase)
					.Select(static x => new LicenseSection
					{
						Body = $"""
							The above components are licensed under {x}. Refer to each package or
							its repository for the authoritative license text.
							""",
						License = x,
						Title = x
					})
			];
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Lists the sections of the licenses that the notices quote, in their order.
		/// </summary>
		/// <param name="appLicense">License of the application: an Apache-2.0 application carries the Apache text in its
		/// own LICENSE file.</param>
		private static IEnumerable<LicenseSection> ListQuoted(string appLicense)
		{
			yield return new LicenseSection
			{
				Body = appLicense.Equals("Apache-2.0", StringComparison.OrdinalIgnoreCase)
					? """
						    These components are licensed under the Apache License, Version 2.0. The full
						    text of the Apache License 2.0 is reproduced in the LICENSE file that
						    accompanies this software and is also available at:

						        http://www.apache.org/licenses/LICENSE-2.0
						"""
					: """
						    These components are licensed under the Apache License, Version 2.0. The full
						    text of the Apache License 2.0 is available at:

						        http://www.apache.org/licenses/LICENSE-2.0
						""",
				License = "Apache-2.0",
				Title = "Apache License, Version 2.0 (Apache-2.0)"
			};

			yield return new LicenseSection
			{
				Body = $"""
					The above components are licensed under the MIT License. Copyright is held by
					the respective authors and contributors of each component. The MIT License
					text is reproduced below:

					{Mit}
					""",
				License = "MIT",
				Title = "MIT License (MIT)"
			};

			yield return new LicenseSection
			{
				Body = $"""
					The above components are licensed under the BSD 3-Clause License:

					{Bsd3}
					""",
				License = "BSD-3-Clause",
				Title = "BSD 3-Clause License (BSD-3-Clause)"
			};

			yield return new LicenseSection
			{
				Body = $"""
					The above components are licensed under the ISC License:

					{Isc}
					""",
				License = "ISC",
				Title = "ISC License (ISC)"
			};

			yield return new LicenseSection
			{
				Body = """
					The above components are in the public domain; the SQLite authors disclaim
					copyright to the source code:

					    https://sqlite.org/copyright.html
					""",
				License = "blessing",
				Title = "SQLite Blessing (blessing)"
			};
		}
		#endregion
	}

	/// <summary>
	/// The text of the third-party notices, built section by section.
	/// </summary>
	internal sealed class NoticesDocument
	{
		#region Data
		/// <summary>
		/// Line above and below the title of a section.
		/// </summary>
		private const string SectionRule = "--------------------------------------------------------------------------";

		/// <summary>
		/// Text built so far.
		/// </summary>
		private readonly StringBuilder _text = new();

		/// <summary>
		/// Number of the last section started.
		/// </summary>
		private int _section;
		#endregion

		#region Methods
		/// <summary>
		/// Adds the section of a component built into a package.
		/// </summary>
		public void AddBundledComponent(BundledComponent component)
		{
			AddHeader(component.Title);

			AddLine(component.Notice);
		}

		/// <summary>
		/// Adds the section of the grammars that TextMateSharp.Grammars bundles, with the license texts their projects
		/// give.
		/// </summary>
		public void AddGrammars(string packageVersion, IReadOnlyList<GrammarComponent> grammars)
		{
			AddHeader("Grammars and color themes bundled in TextMateSharp.Grammars");

			AddLine($"""
				TextMateSharp.Grammars {packageVersion} bundles the TextMate grammars, language
				configurations and color themes of Visual Studio Code (Copyright (c)
				Microsoft Corporation, MIT License) along with a few other open source color
				themes. The grammars come from the projects listed below, under the licenses
				shown. The MIT, BSD 3-Clause and Apache 2.0 texts appear in the sections that
				follow, and the license texts that the projects give with their grammars close
				this section.
				""");

			AddLine();

			foreach (GrammarComponent grammar in grammars)
			{
				string version = grammar.Version is "" or "0.0.0" ? string.Empty : $" {grammar.Version}";

				AddLine($"  * {grammar.Name}{version} - {grammar.License} - {grammar.Url}");
			}

			foreach (IGrouping<string, GrammarComponent> detail in grammars.Where(static x => x.LicenseDetail.Length > 0).GroupBy(static x => x.LicenseDetail))
			{
				AddLine();

				AddLine($"License of {string.Join(", ", detail.Select(static x => x.Name))}:");

				AddLine();

				foreach (string line in detail.Key.Split('\n'))
				{
					AddLine($"    {line}".TrimEnd());
				}
			}
		}

		/// <summary>
		/// Adds the title of the notices and what they hold.
		/// </summary>
		/// <param name="appName">Name of the application.</param>
		/// <param name="generator">Path of the program that writes the notices.</param>
		public void AddIntroduction(string appName, string generator)
		{
			AddLine($"""
				THIRD-PARTY SOFTWARE NOTICES AND INFORMATION
				============================================

				{appName} incorporates, links against, or bundles the third-party
				components listed below. Each component is the property of its respective
				authors and is used under the license indicated. This file is provided to
				comply with the attribution and notice requirements of those licenses.

				This file is generated by {generator} from the resolved
				NuGet dependency graph. The libuiohook (LGPL) and Oniguruma (BSD-2-Clause)
				sections below are maintained manually because these components are built
				into other packages: libuiohook into SharpHook, Oniguruma into GregsEx. The
				section on the grammars is read from the component manifests inside the
				TextMateSharp.Grammars package.
				""");
		}

		/// <summary>
		/// Adds the section of the packages under one license.
		/// </summary>
		public void AddLicense(LicenseSection section, IEnumerable<PackageComponent> packages)
		{
			AddHeader(section.Title);

			foreach (PackageComponent package in packages.OrderBy(static x => x.Id, StringComparer.OrdinalIgnoreCase))
			{
				AddLine($"  * {package.Id} {package.Version} - Copyright (c) {package.Authors}");
			}

			AddLine();

			AddLine(section.Body);
		}

		/// <summary>
		/// Adds the closing notes.
		/// </summary>
		public void AddNotes()
		{
			AddLine();

			AddLine(SectionRule);

			AddLine("Notes");

			AddLine(SectionRule);

			AddLine();

			AddLine("""
				Version numbers reflect the dependencies resolved at generation time and may
				change between releases. Copyright holders are taken from each package's
				metadata; where a holder could not be confirmed, copyright is attributed to
				the respective authors and contributors. For the authoritative and complete
				license text of any component, refer to the package or repository of that
				component.
				""");
		}

		/// <summary>
		/// Gives the text of the notices, with CRLF at the end of every line.
		/// </summary>
		public override string ToString()
		{
			// The texts of the program take the line ends of its checkout.
			return _text.ToString().ReplaceLineEndings("\r\n");
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Starts the next numbered section.
		/// </summary>
		private void AddHeader(string title)
		{
			_section++;

			AddLine();

			AddLine(SectionRule);

			AddLine($"{_section}. {title}");

			AddLine(SectionRule);

			AddLine();
		}

		/// <summary>
		/// Adds a line, or several lines of one text.
		/// </summary>
		private void AddLine(string text = "")
		{
			_text.Append(text).Append('\n');
		}
		#endregion
	}

	/// <summary>
	/// A package that ships with the application, with the license and authors its metadata gives.
	/// </summary>
	internal sealed record PackageComponent
	{
		#region Properties
		/// <summary>
		/// Authors of the package.
		/// </summary>
		public required string Authors { get; init; }

		/// <summary>
		/// Id of the package.
		/// </summary>
		public required string Id { get; init; }

		/// <summary>
		/// SPDX expression of the license, empty when the package names none and has no override.
		/// </summary>
		public required string License { get; init; }

		/// <summary>
		/// Version the restore resolved.
		/// </summary>
		public required string Version { get; init; }
		#endregion
	}

	/// <summary>
	/// The folders that hold the restored packages.
	/// </summary>
	internal sealed class PackageFolders
	{
		#region Data
		/// <summary>
		/// Folders of the packages, in the order the restore searched them.
		/// </summary>
		private readonly IReadOnlyList<string> _roots;
		#endregion

		#region Constructors
		/// <summary>
		/// Initializes a new instance of the <see cref="PackageFolders" /> class.
		/// </summary>
		public PackageFolders(IReadOnlyList<string> roots)
		{
			_roots = roots;
		}
		#endregion

		#region Methods
		/// <summary>
		/// Finds the folder of a package, or null when no folder holds it. NuGet names the folders of a package after
		/// its id and version in lower case.
		/// </summary>
		public string? Find(PackageIdentity package)
		{
			return _roots
				.Select(x => Path.Combine(x, package.Id.ToLowerInvariant(), package.Version.ToLowerInvariant()))
				.FirstOrDefault(Directory.Exists);
		}
		#endregion
	}

	/// <summary>
	/// A package of the resolved graph.
	/// </summary>
	/// <param name="Id">Id of the package.</param>
	/// <param name="Version">Version the restore resolved.</param>
	internal sealed record PackageIdentity(string Id, string Version);

	/// <summary>
	/// Reads the license and authors of a package from its .nuspec.
	/// </summary>
	internal static class PackageMetadata
	{
		#region Data
		/// <summary>
		/// Authors of a package whose metadata names none.
		/// </summary>
		private const string UnnamedAuthors = "its authors and contributors";
		#endregion

		#region Methods
		/// <summary>
		/// Describes a package from the .nuspec in its folder; without a folder, by its overrides alone.
		/// </summary>
		public static PackageComponent Describe(PackageIdentity package, string? folder)
		{
			// NuGet names the .nuspec after the id in lower case.
			string? nuspec = folder is null ? null : Path.Combine(folder, $"{package.Id.ToLowerInvariant()}.nuspec");

			XElement? metadata = File.Exists(nuspec) ? FindChild(XDocument.Load(nuspec).Root, "metadata") : null;

			string? authors = FindChild(metadata, "authors")?.Value;

			return new PackageComponent
			{
				// Runs of whitespace, line breaks among them, become one space.
				Authors = string.IsNullOrEmpty(authors) ? UnnamedAuthors : string.Join(' ', authors.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)),
				Id = package.Id,
				License = ReadExpression(metadata) ?? FindLicenseOverride(package.Id) ?? string.Empty,
				Version = package.Version
			};
		}

		/// <summary>
		/// Describes each package whose license is unknown; empty when every package has one.
		/// </summary>
		public static IEnumerable<string> FindUnlicensed(IEnumerable<PackageComponent> packages)
		{
			return packages
				.Where(static x => x.License.Length == 0)
				.OrderBy(static x => x.Id, StringComparer.OrdinalIgnoreCase)
				.Select(static x => $"{x.Id} {x.Version} names no license in its metadata. Read the license of the package, then add it " +
					"to the license overrides of the generator.");
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Finds a child element by its name in any namespace: the namespace of a .nuspec changes with its schema.
		/// </summary>
		private static XElement? FindChild(XElement? parent, string name)
		{
			return parent?.Elements().FirstOrDefault(x => x.Name.LocalName == name);
		}

		/// <summary>
		/// Gives the license of a package whose metadata carries no SPDX expression, or null when it has none.
		/// </summary>
		private static string? FindLicenseOverride(string id)
		{
			return id.ToLowerInvariant() switch
			{
				// ANGLE, file-based license
				"avalonia.angle.windows.natives" => "BSD-3-Clause",
				// File-based LICENSE (MIT)
				"bogus" => "MIT",
				// File-based LICENSE.txt (MIT)
				"interop.uiautomationclient" => "MIT",
				// File-based LICENSE.txt (SQLite is public domain)
				"sqlite" => "blessing",
				_ => null
			};
		}

		/// <summary>
		/// Reads the SPDX expression of the license, or null when the metadata gives the license otherwise.
		/// </summary>
		private static string? ReadExpression(XElement? metadata)
		{
			XElement? license = FindChild(metadata, "license");

			string expression = license is not null && string.Equals(license.Attribute("type")?.Value, "expression", StringComparison.OrdinalIgnoreCase)
				? license.Value.Trim()
				: string.Empty;

			return expression.Length > 0 ? expression : null;
		}
		#endregion
	}
}
