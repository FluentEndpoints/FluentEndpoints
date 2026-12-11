using System.Collections.Generic;
using System.Linq;

namespace FluentEndpoints.Generators.Models;

internal enum BindingSource
{
    Route,
    Query,
    Header,
    RouteOrQuery,
    QueryOrBody,
    HttpContext,
    HttpRequest,
    HttpResponse,
    User,
    CancellationToken,
    BodyStream,
    BodyPipe,
    Body,
    FormFile,
    FormFiles,
    BindAsync,
    AsParameters,
    Service,
    FormValue,
    Abstract,
    Unsupported,
}

internal static class BindingSourceExtensions
{
    public static bool IsValidated(this BindingSource source)
        => source
            is BindingSource.Route
            or BindingSource.Query
            or BindingSource.Header
            or BindingSource.RouteOrQuery
            or BindingSource.QueryOrBody
            or BindingSource.Body
            or BindingSource.FormFile
            or BindingSource.FormFiles
            or BindingSource.BindAsync
            or BindingSource.AsParameters;
}

internal enum Construction
{
    Constructor,
    Properties,
}

internal enum ValueParser
{
    String,
    StringValues,
    Enum,
    Uri,
    Parsable,
}

internal enum ResponseKind
{
    Void,
    Text,
    Result,
    Json,
    Object,
    Unsupported,
}

internal enum Awaitable
{
    None,
    Task,
    ValueTask,
}

internal sealed record ErrorKeyMemberModel(string Name, string? Key, string? Type);

internal sealed record ErrorKeyMapModel(string Type, EquatableArray<ErrorKeyMemberModel> Members);

internal sealed record ParameterModel(
    string Id,
    string Name,
    string Type,
    BindingSource Source,
    string RequestName,
    bool IsExplicit,
    bool IsOptional,
    bool DisallowsNull,
    bool AllowEmpty,
    bool IsNullableValueType,
    bool IsValueType,
    string? DefaultValue,
    bool HasDefault,
    ValueParser? Parser,
    string ParseType,
    bool IsArray,
    bool IsElementOptional,
    bool IsElementNullableValueType,
    bool IsEndpointMetadataProvider,
    bool IsEndpointParameterMetadataProvider,
    EquatableArray<ParameterModel> Members,
    Construction? Construction,
    string? Detail,
    string? KeyMap)
{
    public bool IsForm => Source is BindingSource.FormFile or BindingSource.FormFiles;

    public bool IsValidated => Source.IsValidated();

    public bool IsTracked
        => Source is BindingSource.Route
                or BindingSource.Query
                or BindingSource.Header
                or BindingSource.RouteOrQuery
                or BindingSource.QueryOrBody
                or BindingSource.Body
                or BindingSource.FormFile
                or BindingSource.FormFiles
                or BindingSource.AsParameters
            || (IsExplicit && Source is BindingSource.BodyStream or BindingSource.BodyPipe);

    public bool CanFail
        => Source switch
        {
            BindingSource.Body => true,
            BindingSource.FormFile or BindingSource.BindAsync => !IsOptional,
            BindingSource.AsParameters => Members.Any(m => m.CanFail),
            BindingSource.Route
                or BindingSource.Query
                or BindingSource.Header
                or BindingSource.RouteOrQuery
                or BindingSource.QueryOrBody
                => Parser is not (ValueParser.String or ValueParser.StringValues)
                    || (!IsArray && !IsOptional),
            _ => false,
        };

    public IEnumerable<ParameterModel> Leaves => Source == BindingSource.AsParameters ? Members : [this];
}

internal sealed record ResponseModel(
    ResponseKind Kind,
    Awaitable Awaitable,
    string? ResultType,
    string? JsonType,
    bool IsEndpointMetadataProvider);

internal sealed record EndpointModel(
    string FullName,
    string MetadataName,
    EquatableArray<ParameterModel> Parameters,
    ResponseModel Response,
    EquatableArray<ErrorKeyMapModel> KeyMaps)
{
    public IEnumerable<ParameterModel> Leaves => Parameters.SelectMany(p => p.Leaves);
}

internal sealed record EndpointIdentity(string Namespace, string Name, string MetadataName, string FullName);

internal sealed record EndpointCandidate(EndpointIdentity Identity, EndpointModel? Model);
