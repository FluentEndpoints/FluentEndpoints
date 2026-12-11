using System.Net;
using System.Text;
using FluentEndpoints.Tests.Harness;

namespace FluentEndpoints.Tests;

public class ParityTests(EndpointApps apps)
{
    private const string Thing = """{"name":"a","quantity":5}""";
    private const string Json = "application/json";

    [Theory]
    [InlineData("/parity/numbers?i=+42")]
    [InlineData("/parity/numbers?i=%2042%20")]
    [InlineData("/parity/numbers?i=4_2")]
    [InlineData("/parity/numbers?i=0x2A")]
    [InlineData("/parity/numbers?i=1e3")]
    [InlineData("/parity/numbers?i=2147483648")]
    [InlineData("/parity/numbers?i=-0")]
    [InlineData("/parity/numbers?i=%D9%A4%D9%A2")]
    [InlineData("/parity/numbers?i=")]
    [InlineData("/parity/numbers?i=1&i=2")]
    [InlineData("/parity/numbers?i=1,000")]
    [InlineData("/parity/numbers?d=1,000.5")]
    [InlineData("/parity/numbers?d=1e308")]
    [InlineData("/parity/numbers?d=1e309")]
    [InlineData("/parity/numbers?d=NaN")]
    [InlineData("/parity/numbers?d=-Infinity")]
    [InlineData("/parity/numbers?d=%E2%88%9E")]
    [InlineData("/parity/numbers?d=.5")]
    [InlineData("/parity/numbers?d=(1)")]
    [InlineData("/parity/numbers?d=1.5e-3")]
    [InlineData("/parity/numbers?d=1,5")]
    [InlineData("/parity/numbers?m=1,000.50")]
    [InlineData("/parity/numbers?m=1e3")]
    [InlineData("/parity/numbers?m=79228162514264337593543950336")]
    [InlineData("/parity/numbers?l=9223372036854775808")]
    [InlineData("/parity/numbers?by=256")]
    [InlineData("/parity/numbers?by=-1")]
    [InlineData("/parity/numbers?fl=3.4e39")]
    [InlineData("/parity/numbers?h=65520")]
    [InlineData("/parity/numbers?h=1.5")]
    [InlineData("/parity/numbers?big=123456789012345678901234567890")]
    [InlineData("/parity/numbers?big=1,000")]
    [InlineData("/parity/numbers?u=340282366920938463463374607431768211456")]
    [InlineData("/parity/numbers?f=True")]
    [InlineData("/parity/numbers?f=TRUE")]
    [InlineData("/parity/numbers?f=1")]
    [InlineData("/parity/numbers?f=%20true%20")]
    [InlineData("/parity/numbers?f=yes")]
    [InlineData("/parity/numbers?c=ab")]
    [InlineData("/parity/numbers?c=")]
    [InlineData("/parity/numbers?c=%20")]
    [InlineData("/parity/numbers?ni=-1")]
    [InlineData("/parity/times?t=1.02:03:04")]
    [InlineData("/parity/times?t=00:00:01.5")]
    [InlineData("/parity/times?t=25:00")]
    [InlineData("/parity/times?t=P1D")]
    [InlineData("/parity/times?g=%7B8f1c6e0a-4c0b-4b8e-9a0a-1f2e3d4c5b6a%7D")]
    [InlineData("/parity/times?g=8f1c6e0a4c0b4b8e9a0a1f2e3d4c5b6a")]
    [InlineData("/parity/times?dt=2024-01-01T10:00:00%2B03:00")]
    [InlineData("/parity/times?dt=2024-01-01")]
    [InlineData("/parity/times?dt=01/02/2024")]
    [InlineData("/parity/times?dt=2024-01-01T10:00:00Z")]
    [InlineData("/parity/times?dto=2024-01-01")]
    [InlineData("/parity/times?dto=2024-01-01T10:00:00%2B03:00")]
    [InlineData("/parity/times?day=2024-02-30")]
    [InlineData("/parity/times?day=2024-02-03T00:00")]
    [InlineData("/parity/times?time=25:00")]
    [InlineData("/parity/times?time=10:00%20PM")]
    [InlineData("/parity/times?uri=http://x/y%3Fz")]
    [InlineData("/parity/times?uri=/rel")]
    [InlineData("/parity/times?uri=%20")]
    [InlineData("/parity/times?uri=")]
    [InlineData("/parity/times?uri=http://%5B::1")]
    [InlineData("/parity/required-times?dt=2024-01-01T10:00:00%2B03:00&dto=2024-01-01&day=2024-02-03&time=10:00")]
    [InlineData("/parity/required-times?dt=%202024-01-01&dto=2024-01-01%20&day=%202024-02-03%20&time=%2010:00")]
    [InlineData("/parity/required-times?dt=x&dto=2024-01-01&day=2024-02-03&time=10:00")]
    [InlineData("/parity/required-times?dt=2024-01-01&dto=x&day=2024-02-03&time=10:00")]
    [InlineData("/parity/required-times?dt=2024-01-01&dto=2024-01-01&day=x&time=10:00")]
    [InlineData("/parity/required-times?dt=2024-01-01&dto=2024-01-01&day=2024-02-03&time=x")]
    [InlineData("/parity/required-times")]
    [InlineData("/parity/time-lists?dt=2024-01-01T10:00:00%2B03:00&dt=2024-01-01")]
    [InlineData("/parity/time-lists?dt=2024-01-01&dt=x&dt=y")]
    [InlineData("/parity/time-lists?dt=")]
    [InlineData("/parity/time-lists?dto=2024-01-01&dto=2024-01-01T10:00:00%2B03:00")]
    [InlineData("/parity/time-lists?day=2024-02-03&day=%202024-02-04%20")]
    [InlineData("/parity/time-lists?day=2024-02-30")]
    [InlineData("/parity/time-lists?time=10:00&time=10:00%20PM")]
    [InlineData("/parity/time-lists?ndt=2024-01-01&ndt=&ndt=2024-01-01T10:00:00%2B03:00")]
    [InlineData("/parity/time-lists?ndt=x&ndt=2024-01-01")]
    [InlineData("/parity/time-lists?ndto=&ndto=2024-01-01")]
    [InlineData("/parity/time-lists?nday=&nday=2024-02-03&nday=x")]
    [InlineData("/parity/time-lists?ntime=10:00&ntime=")]
    [InlineData("/parity/time-lists")]
    [InlineData("/parity/enums?s=1")]
    [InlineData("/parity/enums?s=99")]
    [InlineData("/parity/enums?s=red")]
    [InlineData("/parity/enums?s=Red,Blue")]
    [InlineData("/parity/enums?s=%20Red")]
    [InlineData("/parity/enums?s=-1")]
    [InlineData("/parity/enums?p=Read,Write")]
    [InlineData("/parity/enums?p=3")]
    [InlineData("/parity/enums?p=Read%20,%20Write")]
    [InlineData("/parity/enums?ns=")]
    [InlineData("/parity/enums?ns=Green")]
    [InlineData("/parity/enums?s=")]
    [InlineData("/parity/nullables?a=")]
    [InlineData("/parity/nullables?g=")]
    [InlineData("/parity/nullables?s=")]
    [InlineData("/parity/nullables?d=")]
    [InlineData("/parity/nullables?b=")]
    [InlineData("/parity/nullables?t=")]
    [InlineData("/parity/nullables?link=")]
    [InlineData("/parity/nullables?a=%20")]
    [InlineData("/parity/nullables")]
    [InlineData("/parity/lists?ni=1&ni=&ni=3")]
    [InlineData("/parity/lists?sa=&sa=x")]
    [InlineData("/parity/lists?sh=Red&sh=")]
    [InlineData("/parity/lists?sh=Red&sh=Nope")]
    [InlineData("/parity/lists?dts=2024-01-01&dts=")]
    [InlineData("/parity/lists?sv=")]
    [InlineData("/parity/lists?sv=a&sv=b")]
    [InlineData("/parity/lists?os=&os=a")]
    [InlineData("/parity/lists?links=&links=/a")]
    [InlineData("/parity/lists?nsh=Red&nsh=")]
    [InlineData("/parity/lists?nsh=Red&nsh=Nope")]
    [InlineData("/parity/lists")]
    [InlineData("/parity/float-defaults")]
    [InlineData("/parity/float-defaults?zero=0")]
    [InlineData("/parity/required-values?s=Green&link=http://x/y")]
    [InlineData("/parity/required-values?s=Nope&link=http://x/y")]
    [InlineData("/parity/required-values?s=Green&link=http://%5B::1")]
    [InlineData("/parity/required-values?s=Green")]
    [InlineData("/parity/required-values?link=http://x/y")]
    [InlineData("/parity/required-values")]
    [InlineData("/parity/classes?tag=t-a")]
    [InlineData("/parity/classes")]
    [InlineData("/parity/classes?tag=x")]
    [InlineData("/parity/classes?tag=t-a&maybe=t-b")]
    [InlineData("/parity/classes?tag=t-a&maybe=x")]
    [InlineData("/parity/classes?tag=t-a&maybe=")]
    [InlineData("/parity/classes?tag=t-a&list=t-1&list=t-2")]
    [InlineData("/parity/classes?tag=t-a&list=t-1&list=x&list=y")]
    [InlineData("/parity/classes?tag=t-a&list=t-1&list=")]
    [InlineData("/parity/classes?tag=t-a&optionalList=t-1&optionalList=&optionalList=t-2")]
    [InlineData("/parity/classes?tag=t-a&optionalList=t-1&optionalList=x&optionalList=")]
    [InlineData("/parity/routed/5/n")]
    [InlineData("/parity/routed/5")]
    [InlineData("/parity/routed/x")]
    [InlineData("/parity/routed/5/%20")]
    [InlineData("/parity/routed/5/a%2Fb")]
    [InlineData("/parity/all/a/b%2Fc")]
    [InlineData("/parity/all")]
    [InlineData("/parity/all/")]
    [InlineData("/parity/defaulted")]
    [InlineData("/parity/defaulted/8")]
    public async Task Values_Bind_Like_Rdf(string uri)
    {
        var exchange = await apps.SendAsync(() => new(HttpMethod.Get, uri));

        exchange.ShouldMatchRdf();
    }

    [Theory]
    [InlineData(null, new string[0])]
    [InlineData("X-I", new[] { "1" })]
    [InlineData("X-I", new[] { "1,2" })]
    [InlineData("X-I", new[] { " 7 " })]
    [InlineData("X-I", new[] { "" })]
    [InlineData("X-A", new[] { "1,2" })]
    [InlineData("X-A", new[] { "1, ,2" })]
    [InlineData("X-A", new[] { "\"1,2\",3" })]
    [InlineData("X-A", new[] { "" })]
    [InlineData("X-A", new[] { "1", "2" })]
    [InlineData("X-S", new[] { "a", "b" })]
    [InlineData("X-S", new[] { "a,b" })]
    [InlineData("X-S", new[] { "" })]
    [InlineData("X-T", new[] { "a", "b" })]
    [InlineData("X-N", new[] { "a,b" })]
    [InlineData("X-N", new[] { "" })]
    [InlineData("X-E", new[] { "Red,Blue" })]
    [InlineData("X-E", new[] { "Red,,Blue" })]
    [InlineData("X-E", new[] { "red" })]
    [InlineData("X-O", new[] { "1,,3" })]
    [InlineData("X-O", new[] { "1, ,3" })]
    public async Task Headers_Bind_Like_Rdf(string? name, string[] values)
    {
        var exchange = await apps.SendAsync(() =>
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/parity/headers");

            foreach (var value in values)
            {
                request.Headers.TryAddWithoutValidation(name!, value);
            }

            return request;
        });

        exchange.ShouldMatchRdf();
    }

    [Theory]
    [InlineData("POST", "/body/items", Thing, "application/merge-patch+json", false)]
    [InlineData("POST", "/body/items", Thing, "text/json", false)]
    [InlineData("POST", "/body/items", Thing, null, false)]
    [InlineData("POST", "/body/items", null, null, false)]
    [InlineData("POST", "/body/items", null, Json, false)]
    [InlineData("POST", "/body/items", "", Json, false)]
    [InlineData("POST", "/body/items", "", Json, true)]
    [InlineData("POST", "/body/items", "{}", Json, false)]
    [InlineData("POST", "/body/items", "[]", Json, false)]
    [InlineData("POST", "/body/items", """{"name":"a","quantity":"5"}""", Json, false)]
    [InlineData("POST", "/body/items", """{"NAME":"a","QUANTITY":5}""", Json, false)]
    [InlineData("POST", "/body/items", Thing + " x", Json, false)]
    [InlineData("POST", "/body/items", "﻿" + Thing, Json, false)]
    [InlineData("POST", "/body/items", "/*c*/" + Thing, Json, false)]
    [InlineData("POST", "/body/items", """{"name":"a","quantity":5,}""", Json, false)]
    [InlineData("POST", "/body/items", """{"name":"a","quantity":5.5}""", Json, false)]
    [InlineData("POST", "/body/items", """{"name":"a","quantity":99999999999}""", Json, false)]
    [InlineData("POST", "/body/items", """{"name":"a","name":"b","quantity":1}""", Json, false)]
    [InlineData("POST", "/body/items", Thing, Json, true)]
    [InlineData("POST", "/body/optional", null, null, false)]
    [InlineData("POST", "/body/optional", "", Json, false)]
    [InlineData("POST", "/body/optional", "", "text/plain", false)]
    [InlineData("POST", "/body/optional", "", Json, true)]
    [InlineData("POST", "/body/optional", "null", Json, false)]
    [InlineData("POST", "/body/optional", Thing, "text/plain", false)]
    [InlineData("POST", "/body/optional-number", null, null, false)]
    [InlineData("POST", "/body/optional-number", "null", Json, false)]
    [InlineData("POST", "/body/optional-number", "5", Json, false)]
    [InlineData("POST", "/body/optional-number", "\"5\"", Json, false)]
    [InlineData("POST", "/body/ids", "[1,2]", Json, false)]
    [InlineData("POST", "/body/ids", null, null, false)]
    [InlineData("POST", "/body/ids", "null", Json, false)]
    [InlineData("POST", "/body/ids?ids=1", null, null, false)]
    [InlineData("PUT", "/body/items/x", "{", Json, false)]
    [InlineData("PUT", "/body/items/x", Thing, "text/plain", false)]
    [InlineData("PUT", "/body/items/1", Thing, Json, false)]
    [InlineData("POST", "/special/stream", "raw", "text/plain", false)]
    [InlineData("POST", "/special/stream", null, null, false)]
    public async Task Bodies_Bind_Like_Rdf(string method, string uri, string? body, string? contentType, bool chunked)
    {
        var exchange = await apps.SendAsync(() =>
        {
            var request = new HttpRequestMessage(HttpMethod.Parse(method), uri);

            if (body is not null)
            {
                var bytes = Encoding.UTF8.GetBytes(body);
                request.Content = chunked ? new NonSeekableContent(bytes) : new ByteArrayContent(bytes);
            }

            if (contentType is not null)
            {
                request.Content ??= new ByteArrayContent([]);
                request.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
            }

            return request;
        });

        exchange.ShouldMatchRdf();
    }

    [Fact]
    public async Task Too_Deep_Json_Answers_Like_Rdf()
    {
        var body = new string('[', 70) + new string(']', 70);

        var exchange = await apps.SendAsync(() => Requests.Json(HttpMethod.Post, "/body/items", body));

        exchange.ShouldMatchRdf();
    }
}

file sealed class NonSeekableContent(byte[] bytes) : HttpContent
{
    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        => stream.WriteAsync(bytes).AsTask();

    protected override bool TryComputeLength(out long length)
    {
        length = 0;

        return false;
    }
}
