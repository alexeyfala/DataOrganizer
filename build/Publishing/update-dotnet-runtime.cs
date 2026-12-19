// Pairs with Publish.md.

#:package System.CommandLine
#:include ../Shared/BuildProperties.cs
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

RootCommand command =
[
	with(
		"Pins the bundle to the latest .NET runtime patch of the target framework: writes the version of the patch and " +
		"the SHA-512 of its x64 Windows installer into the bundle project, and changes nothing when the bundle pins " +
		"that patch already.")
];

command.SetAction(static (_, cancellationToken) => PinLatestRuntimeAsync(cancellationToken));

return await command
	.Parse(args)
	.InvokeAsync()
	.ConfigureAwait(false);

static async Task<int> PinLatestRuntimeAsync(CancellationToken cancellationToken)
{
	string framework = BuildProperties.Read("AppTargetFramework");

	Match channel = RuntimePatterns.Framework().Match(framework);

	if (!channel.Success)
	{
		await Console.Error.WriteLineAsync($"The target framework {framework} is not netX.Y.".AsMemory(), cancellationToken).ConfigureAwait(false);

		return 1;
	}

	RuntimeInstaller latest = await RuntimeInstaller.FindLatestAsync(channel.Groups["channel"].Value, cancellationToken).ConfigureAwait(false);

	string project = Path.Combine(RepositoryPaths.Root, "src", "Bundle", "Bundle.wixproj");

	string text = await File.ReadAllTextAsync(project, cancellationToken).ConfigureAwait(false);

	if (RuntimePatterns.Version().Count(text) != 1 || RuntimePatterns.Hash().Count(text) != 1)
	{
		await Console.Error.WriteLineAsync($"{project} must hold one DotNetVersion and one DotNetInstallerSha512.".AsMemory(), cancellationToken).ConfigureAwait(false);

		return 1;
	}

	string oldVersion = RuntimePatterns.Version().Match(text).Value;

	string oldHash = RuntimePatterns.Hash().Match(text).Value;

	if (oldVersion.Equals(latest.Version, StringComparison.OrdinalIgnoreCase) && oldHash.Equals(latest.Hash, StringComparison.OrdinalIgnoreCase))
	{
		Console.WriteLine($"The bundle already pins the .NET runtime {latest.Version}.");

		return 0;
	}

	text = RuntimePatterns.Version().Replace(text, latest.Version);

	text = RuntimePatterns.Hash().Replace(text, latest.Hash);

	// The line ends stay as read, and no byte order mark goes in, as the BOM guard requires.
	await File.WriteAllTextAsync(project, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken).ConfigureAwait(false);

	Console.WriteLine($"The bundle now pins the .NET runtime {latest.Version} (was {oldVersion}).");

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// The x64 Windows installer of a .NET runtime patch.
	/// </summary>
	/// <param name="Version">Version of the patch, such as 11.0.1.</param>
	/// <param name="Hash">SHA-512 of the installer, in hexadecimal, as Microsoft publishes it.</param>
	internal sealed record RuntimeInstaller(string Version, string Hash)
	{
		#region Data
		/// <summary>
		/// Name of the x64 Windows installer among the files of a runtime release.
		/// </summary>
		private const string InstallerName = "dotnet-runtime-win-x64.exe";
		#endregion

		#region Methods
		/// <summary>
		/// Reads the latest runtime patch of a channel, such as 11.0, and its installer from the release metadata of
		/// Microsoft.
		/// </summary>
		/// <exception cref="InvalidDataException">The metadata lists no x64 Windows installer with a hash for the patch.</exception>
		public static async Task<RuntimeInstaller> FindLatestAsync(string channel, CancellationToken cancellationToken)
		{
			using HttpClient client = new();

			string json = await client
				.GetStringAsync(new Uri($"https://builds.dotnet.microsoft.com/dotnet/release-metadata/{channel}/releases.json"), cancellationToken)
				.ConfigureAwait(false);

			using JsonDocument metadata = JsonDocument.Parse(json);

			string version = metadata.RootElement.GetProperty("latest-runtime").GetString()!;

			string? hash = metadata
				.RootElement
				.GetProperty("releases")
				.EnumerateArray()
				.Select(static x => x.TryGetProperty("runtime", out JsonElement runtime) && runtime.ValueKind == JsonValueKind.Object ? runtime : default)
				.Where(x => x.ValueKind == JsonValueKind.Object && x.GetProperty("version").GetString() == version)
				.Take(1)
				.SelectMany(static x => x.GetProperty("files").EnumerateArray())
				.Where(static x => x.GetProperty("name").GetString() == InstallerName)
				.Select(static x => x.TryGetProperty("hash", out JsonElement value) ? value.GetString() : null)
				.FirstOrDefault();

			return string.IsNullOrEmpty(hash)
				? throw new InvalidDataException($"The release metadata of channel {channel} has no x64 Windows runtime installer of .NET {version}.")
				: new RuntimeInstaller(version, hash);
		}
		#endregion
	}

	/// <summary>
	/// Patterns of the runtime pin.
	/// </summary>
	internal static partial class RuntimePatterns
	{
		#region Methods
		/// <summary>
		/// The channel of a target framework, such as 11.0 of net11.0.
		/// </summary>
		[GeneratedRegex(@"^net(?<channel>\d+\.\d+)$")]
		public static partial Regex Framework();

		/// <summary>
		/// The value of DotNetInstallerSha512 in the bundle project.
		/// </summary>
		[GeneratedRegex("(?<=<DotNetInstallerSha512>)[^<]*(?=</DotNetInstallerSha512>)")]
		public static partial Regex Hash();

		/// <summary>
		/// The value of DotNetVersion in the bundle project.
		/// </summary>
		[GeneratedRegex("(?<=<DotNetVersion>)[^<]*(?=</DotNetVersion>)")]
		public static partial Regex Version();
		#endregion
	}
}
