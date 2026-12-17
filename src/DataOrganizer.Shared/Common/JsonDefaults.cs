using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataOrganizer.Shared.Common;

/// <summary>
/// Defaults applied to Json serialization across the application.
/// </summary>
public static class JsonDefaults
{
	#region Properties
	/// <summary>
	/// Json serialization options.
	/// </summary>
	[ExcludeFromCodeCoverage(Justification = "Settings of the format, which a test would only copy")]
	public static JsonSerializerOptions Options { get; } = new()
	{
		WriteIndented = true,
		ReferenceHandler = ReferenceHandler.IgnoreCycles
	};

	/// <summary>
	/// Options of reading the files the application keeps: a <c>null</c> in a non-nullable property or a number outside
	/// an enum fails the reading with a <see cref="JsonException" />.
	/// </summary>
	public static JsonSerializerOptions StrictReadOptions { get; } = new()
	{
		Converters = { new StrictEnumConverterFactory() },
		RespectNullableAnnotations = true
	};
	#endregion
}
