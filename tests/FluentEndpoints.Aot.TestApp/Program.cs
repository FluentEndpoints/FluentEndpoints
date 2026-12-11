using FluentEndpoints.Aot.TestApp;
using FluentEndpoints.Aot.TestApp.Endpoints;
using FluentEndpoints.Validation;

var builder = WebApplication.CreateSlimBuilder(args);

builder.Services
    .ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.TypeInfoResolverChain.Insert(0, AotJsonContext.Default))
    .AddScoped<Greeter>()
    .AddKeyedSingleton<ITextFormat, UpperText>(UpperText.Key)
    .AddSingleton<IValidationMessageProvider, Messages>()
    .AddFluentEndpoints();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();
app.MapFluentEndpoints();

app.Run();
