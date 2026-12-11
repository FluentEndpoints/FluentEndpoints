using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis;

namespace FluentEndpoints.Generators.Parsers;

internal static class ResponseParser
{
    public static ResponseModel Parse(ITypeSymbol returnType)
    {
        (Awaitable Awaitable, ITypeSymbol? Result) unwrapped = returnType.SpecialType == SpecialType.System_Void
            ? (Awaitable.None, null)
            : Unwrap(returnType) ?? (Awaitable.None, returnType);

        if (unwrapped.Result is not { } result)
        {
            return new(ResponseKind.Void, unwrapped.Awaitable, null, null, false);
        }

        var kind = result switch
        {
            { SpecialType: SpecialType.System_String } => ResponseKind.Text,
            { SpecialType: SpecialType.System_Object } or { TypeKind: TypeKind.Dynamic } => ResponseKind.Object,
            { IsRefLikeType: true } or { TypeKind: TypeKind.Pointer or TypeKind.FunctionPointer }
                => ResponseKind.Unsupported,
            _ when Parsability.IsAwaitable(result) && Unwrap(result) is null => ResponseKind.Unsupported,
            _ when result.Is("Microsoft.AspNetCore.Http.IResult") => ResponseKind.Result,
            _ => ResponseKind.Json,
        };

        return new(
            kind,
            unwrapped.Awaitable,
            kind == ResponseKind.Object ? "object" : result.ToCode(SymbolDisplayFormat.FullyQualifiedFormat),
            kind switch
            {
                ResponseKind.Json => result.ToCode(Constants.TypeFormat),
                ResponseKind.Object => "object?",
                _ => null,
            },
            result.Is("Microsoft.AspNetCore.Http.Metadata.IEndpointMetadataProvider"));
    }

    private static (Awaitable Awaitable, ITypeSymbol? Result)? Unwrap(ITypeSymbol type)
        => type switch
        {
            _ when type.HasName("System.Threading.Tasks.Task") => (Awaitable.Task, null),
            _ when type.HasName("System.Threading.Tasks.ValueTask") => (Awaitable.ValueTask, null),
            INamedTypeSymbol named when named.HasName("System.Threading.Tasks.Task", arity: 1)
                => (Awaitable.Task, named.TypeArguments[0]),
            INamedTypeSymbol named when named.HasName("System.Threading.Tasks.ValueTask", arity: 1)
                => (Awaitable.ValueTask, named.TypeArguments[0]),
            _ => null,
        };
}
