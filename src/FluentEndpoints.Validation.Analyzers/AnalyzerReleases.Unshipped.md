; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
FE1001 | FluentEndpoints.Validation | Error | Rule selector must return its parameter or one of its members
FE1002 | FluentEndpoints.Validation | Error | Selector expression is supplied by the compiler
FE1003 | FluentEndpoints.Validation | Error | A condition applies only to the rules added after it
FE1004 | FluentEndpoints.Validation | Error | Rules in a block go through the block's parameter
FE1005 | FluentEndpoints.Validation | Error | Validator takes the scoped IValidator<T>
FE1006 | FluentEndpoints.Validation | Error | Message placeholder must be a name or a member access
