using DataOrganizer.Infrastructure.DialogContracts.Dto;
using DataOrganizer.Workflows.HierarchyExchange.Interfaces;
using System;
using System.IO;
using System.Linq;

namespace DataOrganizer.Workflows.HierarchyExchange.Helpers;

/// <summary>
/// Matches the exchange formats with the files of the file picker.
/// </summary>
internal static class ExchangeFormats
{
	#region Methods
	/// <summary>
	/// Describes the files of <paramref name="format" /> for the file picker.
	/// </summary>
	public static FileTypeFilter CreateFileType(IExchangeFormat format)
	{
		return new()
		{
			MimeTypes = [format.MimeType],
			Name = format.FileTypeName,
			Patterns = [$"*{format.Extension}"]
		};
	}

	/// <summary>
	/// Returns the format of <paramref name="filePath" /> among <paramref name="formats" /> by its extension.
	/// </summary>
	public static TFormat GetFormat<TFormat>(TFormat[] formats, string filePath)
		where TFormat : class, IExchangeFormat
	{
		string extension = Path.GetExtension(filePath);

		// Stryker disable once Linq : First throws for an unknown extension as well, and every caller catches the failure
		return formats.FirstOrDefault(x => x.Extension == extension)
			?? throw new NotSupportedException($@"No exchange format reads ""{extension}"" files.");
	}
	#endregion
}
