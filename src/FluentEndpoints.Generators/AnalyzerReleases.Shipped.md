; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 0.1.0

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FE0001 | FluentEndpoints | Error | Endpoint does not declare a Handle method
FE0002 | FluentEndpoints | Error | Handle has an unsupported signature
FE0003 | FluentEndpoints | Error | Endpoint declares more than one Handle method
FE0004 | FluentEndpoints | Error | Handle takes a service
FE0005 | FluentEndpoints | Error | Form binding is not supported
FE0006 | FluentEndpoints | Error | Handle has more than one body
FE0007 | FluentEndpoints | Error | Parameter cannot be read from the body
FE0008 | FluentEndpoints | Error | Unsupported Handle parameter
FE0009 | FluentEndpoints | Error | Endpoint must choose a validator
FE0010 | FluentEndpoints | Error | Validator does not fit the endpoint
FE0011 | FluentEndpoints | Error | Validator cannot be registered
FE0012 | FluentEndpoints | Error | Unsupported Handle return type
FE0013 | FluentEndpoints | Error | Endpoint type is not supported
FE0014 | FluentEndpoints | Error | Handle is async void
FE0015 | FluentEndpoints | Error | Validator of an [AsParameters] member does not run
FE0016 | FluentEndpoints | Warning | Microsoft's validation runs next to FluentEndpoints endpoints
