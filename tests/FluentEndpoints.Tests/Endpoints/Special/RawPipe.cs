using System.IO.Pipelines;
using System.Text;

namespace FluentEndpoints.Tests.Endpoints.Special;

sealed class RawPipe : IEndpoint
{
    public static void Map(IEndpointBuilder builder)
        => builder.MapPost("/special/pipe");

    public async Task<string> Handle(PipeReader body)
    {
        var result = await body.ReadAtLeastAsync(int.MaxValue);
        var text = Encoding.UTF8.GetString(result.Buffer);
        body.AdvanceTo(result.Buffer.End);

        return text;
    }
}
