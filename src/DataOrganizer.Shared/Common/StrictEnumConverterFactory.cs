using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataOrganizer.Shared.Common;

/// <summary>
/// Gives every enum a <see cref="StrictEnumConverter{TEnum}" />; a nullable enum takes the converter of its enum.
/// </summary>
internal sealed class StrictEnumConverterFactory : JsonConverterFactory
{
	#region Methods
	/// <inheritdoc />
	public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

	/// <inheritdoc />
	public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
	{
		return (JsonConverter)Activator.CreateInstance(typeof(StrictEnumConverter<>).MakeGenericType(typeToConvert))!;
	}
	#endregion
}
