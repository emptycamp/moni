using System.Text.Json.Serialization;

namespace Moni.Models;

/// <summary>Source-generated JSON metadata so (de)serialization works under trimming and AOT.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Profile))]
[JsonSerializable(typeof(DefaultRule))]
internal sealed partial class JsonContext : JsonSerializerContext;
