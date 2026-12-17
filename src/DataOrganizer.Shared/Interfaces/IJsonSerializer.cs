using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DataOrganizer.Shared.Interfaces;

/// <summary>
/// Serializes and deserializes Json through <see cref="System.Text.Json" />.
/// </summary>
public interface IJsonSerializer
{
	#region Methods
	/// <summary>
	/// Deserializes a Json string into <typeparamref name="T"/>.
	/// </summary>
	T? Deserialize<T>(
		[StringSyntax(StringSyntaxAttribute.Json)] string json,
		JsonSerializerOptions? options = null);

	/// <summary>
	/// Deserializes UTF-8 encoded Json bytes into <typeparamref name="T"/>, avoiding the
	/// materialization of an intermediate string in memory.
	/// </summary>
	T? Deserialize<T>(byte[] utf8Json);

	/// <summary>
	/// Asynchronously deserializes Json content directly from a stream, avoiding the materialization
	/// of an intermediate string in memory.
	/// </summary>
	ValueTask<T?> DeserializeAsync<T>(Stream utf8Json, CancellationToken token = default);

	/// <summary>
	/// Serializes data into a Json string.
	/// </summary>
	string Serialize<T>(T value, JsonSerializerOptions? options = null);

	/// <summary>
	/// Asynchronously serializes <paramref name="value"/> directly to <paramref name="utf8Json"/>,
	/// avoiding the materialization of an intermediate string in memory.
	/// </summary>
	Task SerializeAsync<T>(
		Stream utf8Json,
		T value,
		JsonSerializerOptions? options = null,
		CancellationToken token = default);

	/// <summary>
	/// Serializes data directly into UTF-8 encoded Json bytes, avoiding the materialization
	/// of an intermediate string in memory.
	/// </summary>
	byte[] SerializeToUtf8Bytes<T>(T value, JsonSerializerOptions? options = null);
	#endregion
}
