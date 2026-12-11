using Sample.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject(Services.HttpService, "../Sample.HttpService/Sample.HttpService.csproj")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
