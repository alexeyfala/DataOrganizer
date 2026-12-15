using DataOrganizer.Shared.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.Services;

/// <summary>
/// Reads and writes Json through <see cref="JsonSerializer" />.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "A thin wrapper over System.Text.Json")]
public sealed class SystemTextJsonSerializer : IJsonSerializer
{
	#region Methods
	/// <inheritdoc />
	public T? Deserialize<T>(
		[StringSyntax(StringSyntaxAttribute.Json)] string json,
		JsonSerializerOptions? options = null)
	{
		return JsonSerializer.Deserialize<T>(json, options);
	}

	/// <inheritdoc />
	public T? Deserialize<T>(byte[] utf8Json)
	{
		return JsonSerializer.Deserialize<T>(utf8Json);
	}

	/// <inheritdoc />
	public ValueTask<T?> DeserializeAsync<T>(Stream utf8Json, CancellationToken token = default)
	{
		return JsonSerializer.DeserializeAsync<T>(utf8Json, cancellationToken: token);
	}

	/// <inheritdoc />
	public string Serialize<T>(T value, JsonSerializerOptions? options = null)
	{
		return JsonSerializer.Serialize(value, options);
	}

	/// <inheritdoc />
	public Task SerializeAsync<T>(
		Stream utf8Json,
		T value,
		JsonSerializerOptions? options = null,
		CancellationToken token = default)
	{
		return JsonSerializer.SerializeAsync(
			utf8Json,
			value,
			options,
			token);
	}

	/// <inheritdoc />
	public byte[] SerializeToUtf8Bytes<T>(T value, JsonSerializerOptions? options = null)
	{
		return JsonSerializer.SerializeToUtf8Bytes(value, options);
	}
	#endregion
}
