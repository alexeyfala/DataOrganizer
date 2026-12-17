using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataOrganizer.Shared.Common;

/// <summary>
/// Reads and writes an enum as the built-in converter does, but refuses a number that names no member of it; a
/// combination of flags counts as such a number too.
/// </summary>
internal sealed class StrictEnumConverter<TEnum> : JsonConverter<TEnum>
	where TEnum : struct, Enum
{
	#region Data
	/// <summary>
	/// The built-in converter of the enum.
	/// </summary>
	private readonly JsonConverter<TEnum> _converter = (JsonConverter<TEnum>)JsonSerializerOptions
		.Default
		.GetConverter(typeof(TEnum));
	#endregion

	#region Methods
	/// <inheritdoc />
	public override TEnum Read(
		ref Utf8JsonReader reader,
		Type typeToConvert,
		JsonSerializerOptions options)
	{
		TEnum value = _converter.Read(ref reader, typeToConvert, options);

		return Enum.IsDefined(value)
			? value
			: throw new JsonException($"{value} is not a value of {typeof(TEnum).Name}.");
	}

	/// <inheritdoc />
	public override void Write(
		Utf8JsonWriter writer,
		TEnum value,
		JsonSerializerOptions options)
	{
		_converter.Write(writer, value, options);
	}
	#endregion
}
