using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace FluentEndpoints.Generated;

internal sealed class FluentEndpointsOptionsSetup(IHostEnvironment? environment = null)
    : IConfigureOptions<FluentEndpointsOptions>
{
    public void Configure(FluentEndpointsOptions options)
    {
        if (!options.IsBindingErrorDetailsSet)
        {
            options.IncludeBindingErrorDetails = environment?.IsDevelopment() == true;
        }
    }
}
