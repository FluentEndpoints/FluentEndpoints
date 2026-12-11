namespace FluentEndpoints.Validation;

internal readonly record struct PathSegment(string Member, int Index, object? Instance);
