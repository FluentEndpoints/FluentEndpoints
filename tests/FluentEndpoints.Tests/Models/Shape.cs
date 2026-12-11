using System.Text.Json.Serialization;

namespace FluentEndpoints.Tests.Models;

[JsonPolymorphic]
[JsonDerivedType(typeof(Circle), "circle")]
[JsonDerivedType(typeof(Square), "square")]
abstract record Shape;

sealed record Circle(double Radius) : Shape;

sealed record Square(double Side) : Shape;
