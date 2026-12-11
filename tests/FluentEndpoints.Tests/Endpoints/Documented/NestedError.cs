namespace FluentEndpoints.Tests.Endpoints.Documented;

sealed record NestedError(ErrorBody? Inner);
