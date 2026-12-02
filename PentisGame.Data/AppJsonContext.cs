using System.Text.Json.Serialization;
using PentisGame.Data.Models;

namespace PentisGame.Data;

/// <summary>
/// Context source-generated pentru serializarea setărilor.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true)]
[JsonSerializable(typeof(GameSettings))]
public partial class AppJsonContext : JsonSerializerContext
{
}
