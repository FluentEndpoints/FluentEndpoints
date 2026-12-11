namespace FluentEndpoints.Generators.Tests.Helpers;

internal static class SupportedShapes
{
    public static readonly string[] Sources =
    [
        """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics.CodeAnalysis;
        using System.IO;
        using System.IO.Pipelines;
        using System.Reflection;
        using System.Security.Claims;
        using System.Text.Json.Serialization;
        using System.Threading;
        using System.Threading.Tasks;
        using FluentEndpoints;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Http.HttpResults;
        using Microsoft.AspNetCore.Http.Metadata;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.AspNetCore.Mvc.ModelBinding;
        using Microsoft.Extensions.Primitives;

        namespace TestApp.Endpoints;

        enum Color
        {
            Red,
            Blue,
        }

        readonly record struct Point(int X, int Y) : IParsable<Point>
        {
            public static Point Parse(string s, IFormatProvider? provider) => default;

            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Point result)
            {
                result = default;
                return s is not null;
            }
        }

        readonly record struct Money(decimal Amount) : IParsable<Money>
        {
            public static Money Parse(string s, IFormatProvider? provider) => default;

            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Money result)
            {
                result = default;
                return s is not null;
            }
        }

        sealed class Slug : IParsable<Slug>
        {
            public static Slug Parse(string s, IFormatProvider? provider) => new();

            public static bool TryParse(
                [NotNullWhen(true)] string? s,
                IFormatProvider? provider,
                [MaybeNullWhen(false)] out Slug result)
            {
                result = s is null ? null : new();
                return s is not null;
            }
        }

        sealed class NullableValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/nullable");

            public string Handle(Slug slug, Slug other = null!, string term = null!) => "";
        }

        sealed class RouteValue : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/route/{id}");

            public string Handle(int id) => "";
        }

        sealed class QueryValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/query");

            public string Handle(
                string name,
                int page = 1,
                int? size = null,
                Color color = Color.Blue,
                Guid? id = null,
                DateOnly? day = null,
                decimal price = 1.5m,
                string sort = "asc") => "";
        }

        sealed class NamedValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/named/{key}");

            public string Handle(
                [FromRoute(Name = "key")] string k,
                [FromQuery(Name = "q")] string? term,
                [FromHeader(Name = "X-Tenant")] int tenant) => "";
        }

        sealed class CustomValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/custom");

            public string Handle(Point point, Money money, Uri? link, DateTime at, TimeOnly? time) => "";
        }

        sealed class RouteOrQuery : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/either/{id}");

            public string Handle(int id, int other, string? label = "none") => "";
        }

        sealed class LocalNames : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/locals");

            public string Handle(
                string httpContext,
                string endpoint,
                string errors,
                string binder,
                string files,
                string options,
                string services) => "";
        }

        sealed class AnnotatedValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/annotated");

            public string Handle(
                [NotNull] string? required,
                [MaybeNull] string optional,
                [DisallowNull] string? disallowed,
                [DisallowNull] int? number)
            {
                required ??= "";
                return "";
            }
        }

        sealed class Tag : IParsable<Tag>
        {
            public static Tag Parse(string s, IFormatProvider? provider) => new();

            public static bool TryParse(
                [NotNullWhen(true)] string? s,
                IFormatProvider? provider,
                [MaybeNullWhen(false)] out Tag result)
            {
                result = s is null ? null : new();
                return s is not null;
            }
        }

        sealed class LinkGroup
        {
            [MaybeNull]
            public Uri Link { get; set; } = null!;
        }

        sealed class AnnotatedReferences : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/annotated-references");

            public string Handle(
                [MaybeNull] Uri site,
                [MaybeNull] Tag tag,
                [NotNull, DisallowNull] Slug? slug,
                [NotNull, DisallowNull] StringValues? values,
                [NotNull] int? number,
                [AsParameters] LinkGroup group,
                Uri fallback = null!)
            {
                slug ??= new();
                values ??= StringValues.Empty;
                number ??= 0;
                return "";
            }
        }

        sealed class AnnotatedBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/values/annotated-body");

            public string Handle([FromBody, NotNull, DisallowNull] int? count)
            {
                count ??= 0;
                return "";
            }
        }

        sealed class PricedValue : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/price");

            public string Handle(decimal price) => "";
        }

        sealed class Arrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/arrays");

            public string Handle(
                int[] ids,
                string[] names,
                StringValues tags,
                [FromHeader(Name = "X-Codes")] string[] codes) => "";
        }

        sealed class QueryArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/values/arrays");

            public string Handle([FromQuery] int[] ids) => "";
        }

        sealed class OptionalArrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/optional-arrays");

            public string Handle(
                int[]? ids,
                int?[] numbers,
                string[]? names,
                string?[] labels,
                Uri?[] links,
                StringValues? tags,
                [FromHeader(Name = "X-Opt")] StringValues? opt = null,
                StringValues extra = default) => "";
        }

        sealed class StringArrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/string-arrays");

            public string Handle(
                string[] names,
                string?[] labels,
                StringValues? tags,
                [FromHeader(Name = "X-Codes")] string[]? codes) => "";
        }

        sealed class TypedArrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/typed-arrays");

            public string Handle(
                Color[] colors,
                Point[] points,
                Money[] money,
                Slug[] slugs,
                Slug?[] others,
                Uri[] links,
                DateTime[] times,
                DateTimeOffset?[] offsets,
                DateOnly[] days,
                TimeOnly?[] hours,
                Guid[] guids,
                decimal[] prices,
                [FromHeader(Name = "X-Ids")] int[] headerIds,
                [FromHeader(Name = "X-Tags")] StringValues headerTags) => "";
        }

        sealed class Text : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/text");

            public string? Handle() => null;
        }

        sealed class Nothing : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/nothing");

            public void Handle()
            {
            }
        }

        sealed class NothingAsync : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/nothing-async");

            public Task Handle() => Task.CompletedTask;
        }

        sealed class NothingValue : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/nothing-value");

            public ValueTask Handle() => ValueTask.CompletedTask;
        }

        sealed class Result : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/result");

            public IResult Handle() => TypedResults.Ok();
        }

        sealed class TypedResult : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/typed-result");

            public Task<Results<Ok<string>, NotFound>> Handle() => Task.FromResult<Results<Ok<string>, NotFound>>(
                TypedResults.NotFound());
        }

        sealed class NullResult : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/null-result");

            public ValueTask<IResult?> Handle() => ValueTask.FromResult<IResult?>(null);
        }

        sealed class NullTask : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/null-task");

            public Task? Handle() => null;
        }

        sealed class NullDtoTask : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/null-dto-task");

            public Task<Item?>? Handle() => null;
        }

        sealed class NullResultTask : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/null-result-task");

            public Task<IResult?>? Handle() => null;
        }

        sealed record Item(string Name, int Quantity);

        [JsonPolymorphic]
        [JsonDerivedType(typeof(Circle), "circle")]
        abstract record Shape;

        sealed record Circle(double Radius) : Shape;

        sealed class Dto : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/dto");

            public Item Handle() => new("dto", 1);
        }

        sealed class DtoAsync : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/dto-async");

            public Task<Item> Handle() => Task.FromResult(new Item("async", 2));
        }

        sealed class DtoValue : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/dto-value");

            public ValueTask<Item?> Handle() => ValueTask.FromResult<Item?>(null);
        }

        sealed class NullDto : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/null-dto");

            public Item? Handle() => null;
        }

        sealed class Polymorphic : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/shape");

            public Shape Handle() => new Circle(2);
        }

        sealed class Streaming : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/stream");

            public async IAsyncEnumerable<Item> Handle()
            {
                await Task.Yield();
                yield return new("stream", 3);
            }
        }

        sealed class Counted : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/counted");

            public int Handle() => 3;
        }

        sealed class MaybeCounted : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/maybe-counted");

            public Task<int?> Handle() => Task.FromResult<int?>(null);
        }

        sealed class Boxed : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/boxed");

            public object Handle() => "boxed";
        }

        sealed class BoxedAsync : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/boxed-async");

            public Task<object?> Handle() => Task.FromResult<object?>(null);
        }

        sealed class TextAsync : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/text-async");

            public Task<string> Handle() => Task.FromResult("text");
        }

        sealed class TextValue : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/text-value");

            public ValueTask<string?> Handle() => ValueTask.FromResult<string?>(null);
        }

        sealed class Nested : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/nested");

            public Task<Dictionary<string, Item?>?> Handle() => Task.FromResult<Dictionary<string, Item?>?>(null);
        }

        sealed class Elements : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/elements");

            public List<string?> Handle() => [];
        }

        sealed class Untyped : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/untyped");

            public dynamic Handle() => new { Name = "untyped" };
        }

        sealed class UntypedAsync : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/untyped-async");

            public Task<dynamic> Handle() => Task.FromResult<dynamic>(new { Name = "untyped" });
        }

        sealed class Specials : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/special/all");

            public string Handle(
                HttpContext context,
                HttpRequest request,
                HttpResponse response,
                ClaimsPrincipal user,
                CancellationToken token) => "";
        }

        sealed class RawBodies : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/special/raw");

            public string Handle(
                Stream stream,
                PipeReader pipe,
                [FromBody] Stream attributedStream,
                [FromBody] PipeReader attributedPipe) => "";
        }

        sealed class OptionalSpecials : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/special/optional");

            public string Handle(
                HttpContext? context,
                ClaimsPrincipal? user = null,
                CancellationToken token = default,
                Stream? body = null) => "";
        }

        sealed class MixedSpecials : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/special/mixed/{id}");

            public string Handle(int id, HttpRequest request, string name, CancellationToken token) => "";
        }

        readonly record struct Pair(int A, int B);

        sealed class CreateItem : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/items");

            public string Handle(Item item) => "";
        }

        sealed class ExplicitItem : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/explicit");

            public string Handle([FromBody] Item item) => "";
        }

        sealed class OptionalItem : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/optional");

            public string Handle(Item? item) => "";
        }

        sealed class AllowEmptyItem : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/allow-empty");

            public string Handle([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] Item item) => "";
        }

        sealed class StructBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/struct");

            public string Handle(Pair pair) => "";
        }

        sealed class OptionalStructBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/optional-struct");

            public string Handle(Pair? pair) => "";
        }

        sealed class PrimitiveBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/primitive");

            public string Handle([FromBody] int count) => "";
        }

        sealed class ListBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/list");

            public string Handle(List<Item> items) => "";
        }

        sealed class BodyWithValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPut("/body/items/{id}");

            public string Handle(int id, Item item, string? note = null) => "";
        }

        sealed class BodyWithSpecials : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/specials");

            public string Handle(HttpContext context, Item item, CancellationToken token) => "";
        }

        sealed class BodyArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/ids");

            public string Handle(int[] ids) => "";
        }

        sealed class OptionalBodyArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/optional-ids");

            public string Handle(int[]? ids) => "";
        }

        sealed class BodyArrayWithValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/ids/{id}");

            public string Handle(int id, int[] ids, string? note = null) => "";
        }

        sealed class BodyTags : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/tags");

            public string Handle(StringValues tags) => "";
        }

        sealed class TwoArrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/two");

            public string Handle(int[] ids, string[] names) => "";
        }

        sealed class ArrayAndItem : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/array-and-item");

            public string Handle(int[] ids, Item item) => "";
        }

        sealed class ExplicitAndArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/explicit-and-array");

            public string Handle([FromBody] Item item, int[] ids) => "";
        }

        sealed class GetBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/body/get/{id}/{version}");

            public string Handle(
                int id,
                [FromRoute] int version,
                int[] ids,
                string? filter,
                [FromHeader(Name = "X-Tenant")] string tenant,
                Item item) => "";
        }

        sealed class InferredArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/body/inferred-array");

            public int Handle(int[] ids) => ids.Length;
        }

        sealed class FloatDefaults : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/float-defaults");

            public string Handle(
                float ratio = 1.5f,
                float nan = float.NaN,
                float up = float.PositiveInfinity,
                float down = float.NegativeInfinity,
                double dnan = double.NaN,
                double dup = double.PositiveInfinity,
                double ddown = double.NegativeInfinity,
                double zero = -0.0,
                double half = 0.5,
                decimal money = -0.0m) => "";
        }

        readonly record struct Tagged(int Id) : IParsable<Tagged>, IEndpointParameterMetadataProvider
        {
            public static Tagged Parse(string s, IFormatProvider? provider) => default;

            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Tagged result)
            {
                result = default;
                return s is not null;
            }

            public static void PopulateMetadata(ParameterInfo parameter, EndpointBuilder builder)
            {
            }
        }

        readonly record struct Priced(decimal Amount) : IParsable<Priced>, IEndpointMetadataProvider
        {
            public static Priced Parse(string s, IFormatProvider? provider) => default;

            public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? provider, out Priced result)
            {
                result = default;
                return s is not null;
            }

            public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder)
            {
            }
        }

        sealed class MetadataValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/metadata");

            public string Handle(Tagged tagged, Priced priced) => "";
        }

        sealed class RequiredPaging
        {
            [SetsRequiredMembers]
            public RequiredPaging(long page)
            {
                Page = page;
                Sort = "asc";
            }

            public long Page { get; }

            public required string Sort { get; init; }
        }

        sealed class PagedList : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/grouped/paged-list");

            public string Handle([AsParameters] RequiredPaging paging) => "";
        }

        sealed class DefaultedText : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/defaulted-text");

            public string Handle([FromBody] string text = "x") => "";
        }

        sealed class NullableText : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/nullable-text");

            public string Handle([FromBody] string? text = "x") => "";
        }

        sealed class DefaultedNumber : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/defaulted-number");

            public string Handle([FromBody] int? number = 5) => "";
        }

        sealed class OptionalNumber : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/optional-number");

            public string Handle([FromBody] int? number) => "";
        }

        sealed class DefaultedColor : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/defaulted-color");

            public string Handle([FromBody] Color? color = Color.Blue) => "";
        }

        sealed class DefaultedPrice : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/defaulted-price");

            public string Handle([FromBody] decimal? price = 1.5m) => "";
        }

        sealed class DefaultedCount : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/defaulted-count");

            public string Handle([FromBody] int count = 5) => "";
        }

        sealed class OptionalTags : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/optional-tags");

            public string Handle(StringValues? tags) => "";
        }

        sealed class Upload : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/upload");

            public string Handle(IFormFile file) => "";
        }

        sealed class UploadMany : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/many");

            public string Handle(IFormFileCollection files) => "";
        }

        sealed class UploadNamed : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/named");

            public string Handle([FromForm(Name = "doc")] IFormFile file) => "";
        }

        sealed class UploadOptional : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/optional");

            public string Handle(IFormFile? file, IFormFileCollection? files, IFormFile? other = null) => "";
        }

        sealed class UploadAttributed : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/attributed");

            public string Handle(
                [FromForm] IFormFile file,
                [FromForm] IFormFileCollection files,
                [FromForm(Name = "")] IFormFileCollection more) => "";
        }

        sealed class UploadAll : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/all/{id}");

            public string Handle(
                int id,
                IFormFile file,
                IFormFileCollection files,
                IFormFile other,
                string? note = null,
                CancellationToken token = default) => "";
        }

        sealed class FormAndArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/form-and-array");

            public string Handle(IFormFile file, int[] ids) => "";
        }

        sealed record SearchQuery(
            string Area,
            int Page,
            [FromQuery(Name = "q")] string? Term,
            [FromHeader(Name = "X-Tenant")] string Tenant);

        sealed class GroupedSearch : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/grouped/search/{area}");

            public string Handle([AsParameters] SearchQuery query) => "";
        }

        struct FilterQuery
        {
            public int Top { get; set; }

            public bool Desc { get; set; }
        }

        sealed class GroupedFilter : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/grouped/filter")
                    .DisableValidation();

            public string Handle([AsParameters] FilterQuery query) => "";
        }

        sealed record UpdateRequest(int Id, [FromBody] Item Body);

        sealed class GroupedUpdate : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapPut("/grouped/update/{id}")
                    .DisableValidation();

            public string Handle([AsParameters] UpdateRequest request) => "";
        }

        sealed record Paging(
            int Page = 1,
            string Sort = "name",
            Color Color = Color.Blue,
            decimal Price = 1.5m,
            int? Take = null,
            Point? Corner = null);

        sealed class Sorting
        {
            [FromQuery(Name = "sort")]
            public string? By { get; set; }

            [FromHeader(Name = "X-Desc")]
            public bool? Descending { get; init; }

            [FromHeader(Name = "X-Codes")]
            public string[]? Codes { get; set; }

            public required string Kind { get; init; }

            public Money Cost { get; set; }

            public Slug? Tag { get; set; }

            public Guid? Id { get; set; }

            public int[] Ids { get; set; } = [];

            public StringValues Tags { get; set; }

            public string? @event { get; set; }
        }

        sealed class GroupedList : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/grouped/list/{id}")
                    .DisableValidation();

            public string Handle(
                int id,
                [AsParameters] Paging paging,
                [AsParameters] Sorting sorting,
                CancellationToken token) => "";
        }

        sealed record Surroundings(
            HttpContext Context,
            HttpRequest Request,
            HttpResponse Response,
            ClaimsPrincipal User,
            CancellationToken Token,
            Stream Body,
            [FromBody] PipeReader Reader);

        sealed class GroupedSpecial : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/grouped/special");

            public string Handle([AsParameters] Surroundings scene) => "";
        }

        sealed record Submission(
            [FromForm(Name = "doc")] IFormFile Document,
            IFormFileCollection Files,
            IFormFile? Extra,
            string? Note);

        sealed class GroupedFiles : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/grouped/submit");

            public string Handle([AsParameters] Submission submission) => "";
        }

        sealed record TagQuery(string[] Tags);

        sealed class GroupedTagsPost : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/grouped/tags");

            public string Handle([AsParameters] TagQuery query) => "";
        }

        sealed class GroupedTagsGet : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/grouped/tags");

            public string Handle([AsParameters] TagQuery query) => "";
        }

        readonly record struct Window(int Offset, int Length);

        sealed class Wrapper<T>
        {
            public T Value { get; set; } = default!;
        }

        sealed class Settings
        {
            public Settings()
            {
            }

            public Settings(int other)
            {
            }

            public int Size { get; set; }
        }

        sealed class Empty;

        sealed record Box<T>(T Content);

        sealed class GroupedMisc : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/grouped/misc")
                    .DisableValidation();

            public string Handle(
                [AsParameters] Window window,
                [AsParameters] Wrapper<int> wrapper,
                [AsParameters] Settings settings,
                [AsParameters] Empty empty,
                [AsParameters] Box<int> box) => "";
        }

        sealed record JsonBag([FromBody] Dictionary<string, List<string?>>? Map, [FromQuery] string?[] Tags);

        sealed class GroupedJsonBag : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/grouped/bag");

            public string Handle([AsParameters] JsonBag bag) => "";
        }

        class VirtualPaging
        {
            public virtual required int Page { get; set; }
        }

        sealed class OverriddenPaging : VirtualPaging
        {
            public override required int Page { get; set; }
        }

        sealed class GroupedOverridden : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/grouped/overridden")
                    .DisableValidation();

            public string Handle([AsParameters] OverriddenPaging paging) => "";
        }

        sealed record Aliased([FromQuery(Name = "page")] string? Alias);

        sealed class GroupedNames : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/grouped/names")
                    .DisableValidation();

            public string Handle(
                int page,
                HttpContext Page,
                Stream Take,
                [AsParameters] Paging paging,
                [AsParameters] Aliased aliased) => "";
        }

        readonly record struct Crate<T>(T Value);

        sealed class NullableBoxBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/box");

            public string Handle([FromBody] Box<string?>? box) => "";
        }

        sealed class NullableCrateBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/crate");

            public string Handle([FromBody] Crate<string?>? crate) => "";
        }

        sealed class NullablePairBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/pair");

            public string Handle([FromBody] KeyValuePair<string, string?>? pair) => "";
        }

        sealed class GroupedGenerics : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/grouped/generics");

            public string Handle([AsParameters] Wrapper<string?> wrapper, [AsParameters] Box<string?> box) => "";
        }

        sealed class BoundContext : IBindableFromHttpContext<BoundContext>
        {
            public static ValueTask<BoundContext?> BindAsync(HttpContext context, ParameterInfo parameter)
                => ValueTask.FromResult<BoundContext?>(new());
        }

        sealed class BoundHidden : IBindableFromHttpContext<BoundHidden>
        {
            static ValueTask<BoundHidden?> IBindableFromHttpContext<BoundHidden>.BindAsync(
                HttpContext context,
                ParameterInfo parameter)
                => ValueTask.FromResult<BoundHidden?>(new());
        }

        abstract class BoundBase<T> : IBindableFromHttpContext<T>
            where T : BoundBase<T>, new()
        {
            public static ValueTask<T?> BindAsync(HttpContext context, ParameterInfo parameter)
                => ValueTask.FromResult<T?>(new T());
        }

        sealed class BoundDerived : BoundBase<BoundDerived>;

        sealed class BoundGeneric<T> : IBindableFromHttpContext<BoundGeneric<T>>
        {
            public static ValueTask<BoundGeneric<T>?> BindAsync(HttpContext context, ParameterInfo parameter)
                => ValueTask.FromResult<BoundGeneric<T>?>(null);
        }

        sealed record BoundPrivate(string Name)
        {
            internal static ValueTask<BoundPrivate?> BindAsync(HttpContext context)
                => ValueTask.FromResult<BoundPrivate?>(null);
        }

        sealed record BoundScene(
            BoundContext Context,
            BoundHidden? Hidden);

        sealed class BoundSettings
        {
            public BoundHidden? Hidden { get; set; }

            public required BoundContext Context { get; init; }
        }

        sealed class BindContext : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/context");

            public string Handle(BoundContext bound, BoundContext? maybe, BoundContext other = null!) => "";
        }

        sealed class BindHidden : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/hidden");

            public string Handle(BoundContext bound, BoundHidden hidden) => "";
        }

        sealed class BindInherited : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/inherited");

            public string Handle(
                BoundDerived derived,
                BoundGeneric<string?> generic,
                BoundGeneric<string?>? maybe) => "";
        }

        sealed class BindOptional : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/optional");

            public string Handle(BoundContext? maybe, BoundHidden? hidden = null) => "";
        }

        sealed class BindWithArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/bind/array");

            public string Handle(int[] ids, BoundContext bound) => "";
        }

        sealed class BindWithBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPut("/bind/body/{id}");

            public string Handle(
                int id,
                BoundContext bound,
                Item item,
                string? note = null,
                CancellationToken token = default) => "";
        }

        sealed class BindWithFile : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/bind/file");

            public string Handle(IFormFile file, BoundContext bound) => "";
        }

        sealed class BindPrivate : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/bind/private");

            public string Handle(BoundPrivate body) => "";
        }

        sealed class BindGroups : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/groups");

            public string Handle([AsParameters] BoundScene scene, [AsParameters] BoundSettings settings) => "";
        }

        sealed class BindNames : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapGet("/bind/names")
                    .DisableValidation();

            public string Handle(
                BoundContext Page,
                BoundHidden Take,
                BoundContext httpContext,
                BoundHidden errors,
                BoundHidden? options,
                [AsParameters] Paging paging) => "";
        }

        sealed record Ledger(
            [property: JsonPropertyName("ref")] string Reference,
            List<Entry> Entries,
            Entry[][] Pages,
            Dictionary<string, Entry> Index,
            Category? Category,
            Wrapper<Entry> Wrapped,
            ITagged? Tagged,
            string @class);

        sealed record Entry(decimal Amount, Entry? Previous);

        sealed class Category
        {
            public string Name { get; set; } = "";

            public Category? Parent { get; set; }

            public List<Category> Children { get; set; } = [];
        }

        interface ILabeled
        {
            string Label { get; }
        }

        interface ITagged : ILabeled
        {
            string Tag { get; }
        }

        sealed class ErrorKeys
        {
            public string Name { get; set; } = "";
        }

        sealed class ValidatedKeys : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/validated/keys");

            public string Handle(ErrorKeys keys) => "";
        }

        sealed class ValidatedTags : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/validated/tags");

            public string Handle([FromBody] ITagged tagged) => "";
        }

        sealed class ValidatedPoints : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/validated/points/{id}");

            public string Handle(int id, Point[] points) => "";
        }

        sealed record DynamicGroup(int Id, [FromBody] dynamic Body);

        sealed class DynamicBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/dynamic");

            public string Handle([FromBody] dynamic body) => "";
        }

        sealed class GroupedDynamic : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapPost("/grouped/dynamic/{id}")
                    .DisableValidation();

            public string Handle([AsParameters] DynamicGroup group) => "";
        }
        """,
        """
        #nullable disable

        using FluentEndpoints;
        using Microsoft.AspNetCore.Builder;

        namespace TestApp.Endpoints;

        sealed class ObliviousValues : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/oblivious");

            public string Handle(string name, System.Uri link, Slug slug) => name;
        }

        sealed class ObliviousArrays : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/values/oblivious-arrays");

            public string Handle(
                string[] names,
                System.Uri[] links,
                Slug[] slugs,
                int[] ids,
                Microsoft.Extensions.Primitives.StringValues tags) => "";
        }

        sealed class ObliviousJson : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/responses/oblivious");

            public System.Threading.Tasks.Task<System.Collections.Generic.List<string>> Handle() => null;
        }

        sealed class ObliviousSpecials : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/special/oblivious");

            public string Handle(
                Microsoft.AspNetCore.Http.HttpContext context,
                System.Security.Claims.ClaimsPrincipal user,
                System.Threading.CancellationToken token,
                System.IO.Stream body) => "";
        }

        sealed class ObliviousBody : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/oblivious");

            public string Handle(Item item) => "";
        }

        sealed class ObliviousBodyArray : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/oblivious-ids");

            public string Handle(int[] ids) => "";
        }

        sealed class ObliviousText : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/body/oblivious-text");

            public string Handle([Microsoft.AspNetCore.Mvc.FromBody] string text = "x") => "";
        }

        sealed class ObliviousFiles : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapPost("/files/oblivious");

            public string Handle(
                Microsoft.AspNetCore.Http.IFormFile file,
                Microsoft.AspNetCore.Http.IFormFileCollection files) => "";
        }

        sealed class ObliviousOptions
        {
            public required string Kind { get; set; }

            public string Note { get; set; }

            public Slug Tag { get; set; }

            [Microsoft.AspNetCore.Mvc.FromBody]
            public Item Payload { get; set; }
        }

        sealed class ObliviousGroup : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapPost("/grouped/oblivious")
                    .DisableValidation();

            public string Handle([Microsoft.AspNetCore.Http.AsParameters] ObliviousOptions options) => "";
        }

        sealed record ObliviousRecord(string Name, Slug Tag, int[] Ids);

        sealed class ObliviousRecordGroup : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/grouped/oblivious-record");

            public string Handle([Microsoft.AspNetCore.Http.AsParameters] ObliviousRecord record) => "";
        }

        sealed class ObliviousBound : IEndpoint
        {
            public static void Map(IEndpointBuilder builder) => builder.MapGet("/bind/oblivious");

            public string Handle(BoundContext bound, BoundHidden hidden, BoundGeneric<string> generic) => "";
        }
        """,
    ];

    public const string Validators =
        """
        using System.Collections.Generic;
        using FluentEndpoints;
        using FluentEndpoints.Validation;

        namespace TestApp.Endpoints;

        sealed class ItemValidator : Validator<Item>
        {
            public ItemValidator() => RuleFor(x => x.Name).NotEmpty();
        }

        sealed class PairValidator : Validator<Pair>;

        sealed class LedgerValidator : Validator<Ledger>;

        sealed class StrictLedgerValidator : Validator<Ledger>;

        sealed class ValidatedLedger : IEndpoint
        {
            public static void Map(IEndpointBuilder builder)
                => builder
                    .MapPost("/validated/ledger")
                    .AddValidation<LedgerValidator>();

            public string Handle(Ledger ledger) => "";
        }

        sealed class ItemsValidator : Validator<List<Item?>>;

        sealed class CountValidator : Validator<int>;

        class Validators
        {
            protected internal sealed class SearchValidator : Validator<SearchQuery>;
        }
        """;
}
