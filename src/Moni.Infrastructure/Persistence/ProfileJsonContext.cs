using System.Text.Json.Serialization;
using Moni.Domain.Models;

namespace Moni.Infrastructure.Persistence;

/// <summary>Source-generated JSON metadata so (de)serialization works under trimming and AOT.</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Profile))]
[JsonSerializable(typeof(DefaultRule))]
internal sealed partial class ProfileJsonContext : JsonSerializerContext;
