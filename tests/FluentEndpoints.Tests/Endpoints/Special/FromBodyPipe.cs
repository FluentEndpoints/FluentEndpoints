using System.IO.Pipelines;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class FromBodyPipe : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/from-body-pipe");

    public async Task<string> Handle([FromBody] PipeReader body)
    {
        var result = await body.ReadAtLeastAsync(int.MaxValue);
        var text = Encoding.UTF8.GetString(result.Buffer);
        body.AdvanceTo(result.Buffer.End);

        return text;
    }
}
