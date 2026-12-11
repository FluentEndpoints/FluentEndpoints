namespace FluentEndpoints.Validation.Tests.Helpers;

internal sealed class ServiceProviderStub(params object[] services) : IServiceProvider
{
    public int Resolutions { get; private set; }

    public object? GetService(Type serviceType)
    {
        Resolutions++;
        return services.FirstOrDefault(serviceType.IsInstanceOfType);
    }
}
