using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentEndpoints.Aot.TestApp.Endpoints;
using Microsoft.Extensions.Primitives;

namespace FluentEndpoints.Aot.TestApp;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Item))]
[JsonSerializable(typeof(Item[]))]
[JsonSerializable(typeof(IAsyncEnumerable<Item>))]
[JsonSerializable(typeof(Address))]
[JsonSerializable(typeof(Shipment))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(SearchQuery))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(Shade))]
[JsonSerializable(typeof(DateOnly))]
[JsonSerializable(typeof(Uri))]
[JsonSerializable(typeof(StringValues))]
[JsonSerializable(typeof(IFormFile))]
[JsonSerializable(typeof(IFormFileCollection))]
[JsonSerializable(typeof(Stream))]
[JsonSerializable(typeof(PipeReader))]
sealed partial class AotJsonContext : JsonSerializerContext;
