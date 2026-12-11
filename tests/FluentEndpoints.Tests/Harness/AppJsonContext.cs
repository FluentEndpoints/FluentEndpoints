using System.Text.Json.Serialization;
using FluentEndpoints.Tests.Endpoints.Chosen;
using FluentEndpoints.Tests.Endpoints.Documented;
using FluentEndpoints.Tests.Models;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Harness;

[JsonSerializable(typeof(Address))]
[JsonSerializable(typeof(ErrorBody))]
[JsonSerializable(typeof(ErrorBody[]))]
[JsonSerializable(typeof(Item))]
[JsonSerializable(typeof(NestedError))]
[JsonSerializable(typeof(ProblemDetails))]
sealed partial class AppJsonContext : JsonSerializerContext;
