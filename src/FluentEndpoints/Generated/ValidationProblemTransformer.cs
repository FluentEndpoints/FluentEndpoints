using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace FluentEndpoints.Generated;

internal sealed class ValidationProblemTransformer(
    IOptions<JsonOptions> jsonOptions,
    IOptions<FluentEndpointsOptions> endpointOptions)
    : IOpenApiOperationTransformer, IConfigureNamedOptions<OpenApiOptions>
{
    private const string ProblemJson = "application/problem+json";

    public void Configure(OpenApiOptions options) => options.AddOperationTransformer(this);

    public void Configure(string? name, OpenApiOptions options) => Configure(options);

    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (operation.Responses?.GetValueOrDefault("400")?.Content is not { } content
            || !metadata.Any(item => item is MethodInfo { Name: "Handle", ReflectedType: { } type }
                && type.IsAssignableTo(typeof(IEndpoint))))
        {
            return;
        }

        List<(string ContentType, Type Type)> bodies = [];

        foreach (var item in metadata)
        {
            Type? type;
            IEnumerable<string> contentTypes;

            if (item is IProducesResponseTypeMetadata { StatusCode: StatusCodes.Status400BadRequest } produces)
            {
                (type, contentTypes) = (produces.Type, produces.ContentTypes);
            }
            else if (item is IApiResponseMetadataProvider { StatusCode: StatusCodes.Status400BadRequest } provider)
            {
                var declared = new MediaTypeCollection();
                provider.SetContentTypes(declared);
                (type, contentTypes) = (provider.Type, declared);
            }
            else
            {
                continue;
            }

            if (type is null || type == typeof(void))
            {
                continue;
            }

            foreach (var contentType in contentTypes.DefaultIfEmpty(
                type == typeof(string) ? "text/plain" : "application/json"))
            {
                bodies.Add((contentType, type));
            }
        }

        foreach (var types in bodies
            .Distinct()
            .GroupBy(body => body.ContentType, body => body.Type))
        {
            var existing = content.TryGetValue(types.Key, out var entry) ? entry.Schema : null;
            var documented = context.Description.SupportedResponseTypes
                .Where(response => response.StatusCode == StatusCodes.Status400BadRequest
                    && response.ApiResponseFormats.Any(format => format.MediaType == types.Key))
                .ToList();
            List<IOpenApiSchema> schemas = [];

            foreach (var type in types)
            {
                if (existing is not null && documented is [{ Type: var documentedType }] && documentedType == type)
                {
                    schemas.Add(WithErrorCodes(existing, type, types.Key));
                    continue;
                }

                var id = context.ApplicationServices
                    .GetRequiredService<IOptionsMonitor<OpenApiOptions>>()
                    .Get(context.DocumentName)
                    .CreateSchemaReferenceId(jsonOptions.Value.SerializerOptions.GetTypeInfo(type));

                schemas.Add(
                    WithErrorCodes(
                        !string.IsNullOrEmpty(id) && context.Document?.Components?.Schemas?.ContainsKey(id) == true
                            ? new OpenApiSchemaReference(id, context.Document)
                            : await context.GetOrCreateSchemaAsync(type, cancellationToken: cancellationToken),
                        type,
                        types.Key));
            }

            var body = schemas is [var schema] ? schema : new OpenApiSchema { AnyOf = schemas };

            if (entry is OpenApiMediaType mediaType)
            {
                mediaType.Schema = body;
            }
            else
            {
                content[types.Key] = new OpenApiMediaType { Schema = body };
            }
        }
    }

    private IOpenApiSchema WithErrorCodes(IOpenApiSchema schema, Type type, string contentType)
        => endpointOptions.Value.IncludeErrorCodes
            && type == typeof(HttpValidationProblemDetails)
            && contentType == ProblemJson
                ? new OpenApiSchema
                {
                    AllOf =
                    [
                        schema,
                        new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["errorCodes"] = new OpenApiSchema
                                {
                                    Type = JsonSchemaType.Object,
                                    AdditionalProperties = new OpenApiSchema
                                    {
                                        Type = JsonSchemaType.Array,
                                        Items = new OpenApiSchema
                                        {
                                            Type = JsonSchemaType.String | JsonSchemaType.Null,
                                        },
                                    },
                                },
                            },
                        },
                    ],
                }
                : schema;
}
