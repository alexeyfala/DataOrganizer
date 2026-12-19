#:package System.CommandLine
#:include ../Shared/RepositoryPaths.cs

using DataOrganizer.Build;
using System.CommandLine;
using System.Globalization;
using System.Text;

RootCommand command =
[
	with(
		"Makes an RTF copy of the license of the repository for the license dialog of the installer, which shows only " +
		"RTF. The build of the installer runs it first.")
];

command.SetAction(static _ => WriteRtfLicense());

return command.Parse(args).Invoke();

static int WriteRtfLicense()
{
	string source = Path.Combine(RepositoryPaths.Root, "LICENSE");

	string target = Path.Combine(RepositoryPaths.Root, "src", "Setup", "LICENSE.rtf");

	string[] lines = File.ReadAllText(source).Split(["\r\n", "\r", "\n"], StringSplitOptions.None);

	// The line end at the end of the file leaves one empty line, which is no line of the license.
	if (lines is [.., ""])
	{
		lines = lines[..^1];
	}

	File.WriteAllText(target, RtfText.Create(lines), Encoding.ASCII);

	Console.WriteLine($"Wrote {target} ({RtfText.FontName} {RtfText.FontSize}pt, {lines.Length} lines)");

	return 0;
}

namespace DataOrganizer.Build
{
	/// <summary>
	/// Writes plain text as an RTF document in a monospace font, which keeps the fixed-width layout of the text.
	/// </summary>
	internal static class RtfText
	{
		#region Data
		/// <summary>
		/// Name of the font of the document.
		/// </summary>
		public const string FontName = "Consolas";

		/// <summary>
		/// Size of the font of the document, in points.
		/// </summary>
		public const int FontSize = 9;

		/// <summary>
		/// Line end of the document.
		/// </summary>
		private const string LineEnd = "\r\n";
		#endregion

		#region Methods
		/// <summary>
		/// Makes a document of the lines, one paragraph each.
		/// </summary>
		public static string Create(IEnumerable<string> lines)
		{
			StringBuilder rtf = new();

			// \fs takes the size in half-points.
			rtf
				.Append(CultureInfo.InvariantCulture, $@"{{\rtf1\ansi\ansicpg1252\deff0{{\fonttbl{{\f0\fmodern\fcharset0 {FontName};}}}}{LineEnd}")
				.Append(CultureInfo.InvariantCulture, $@"\fs{FontSize * 2}{LineEnd}");

			foreach (string line in lines)
			{
				AppendEscaped(rtf, line);

				rtf.Append(@"\par" + LineEnd);
			}

			return rtf
				.Append('}' + LineEnd)
				.ToString();
		}
		#endregion

		#region Helpers
		/// <summary>
		/// Appends a line with a backslash before a backslash and a brace, and a character beyond ASCII as a \uN run.
		/// </summary>
		private static void AppendEscaped(StringBuilder rtf, string line)
		{
			foreach (char symbol in line)
			{
				switch (symbol)
				{
					case '\\' or '{' or '}':
						rtf
							.Append('\\')
							.Append(symbol);

						break;

					// \uN takes a signed 16-bit number; ? is what a reader without Unicode shows instead.
					case > (char)127:
						rtf.Append(CultureInfo.InvariantCulture, $@"\u{(short)symbol}?");

						break;

					default:
						rtf.Append(symbol);

						break;
				}
			}
		}
		#endregion
	}
}
