using System;
using System.CodeDom.Compiler;
using System.Linq;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace FluentEndpoints.Generators.Emitters;

internal static class ParameterEmitter
{
    public static void WriteRouteChecks(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var leaves = endpoint.Leaves;

        if (!leaves.Any(p => p.Source is BindingSource.Route or BindingSource.RouteOrQuery))
        {
            return;
        }

        foreach (var parameter in leaves)
        {
            var contains = $"RequestBinder.IsRoute(options, {Key(parameter)})";

            if (parameter.Source == BindingSource.RouteOrQuery)
            {
                writer.WriteLine($"var isRoute{parameter.Id} = {contains};");
            }
            else if (parameter.Source == BindingSource.Route)
            {
                var message = SymbolDisplay.FormatLiteral($"'{parameter.RequestName}' is not a route parameter.", true);
                WriteBranch(writer, $"if (!{contains})", $"throw new InvalidOperationException({message});");
            }
        }

        writer.WriteLineNoTabs(string.Empty);
    }

    public static void WriteBodyChecks(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var leaves = endpoint.Leaves;

        if (leaves.Any(p => p is { Source: BindingSource.Body, IsExplicit: false }))
        {
            writer.WriteLine("if (options.DisableInferBodyFromParameters)");
            writer.WriteLine("{");
            writer.Indent++;
            writer.WriteLine("throw RequestBody.InferredBodyError(");
            writer.WriteLine("[");
            writer.Indent++;

            foreach (var parameter in endpoint.Parameters.SelectMany(p => p.Members.Append(p)))
            {
                if (TrackedSource(parameter) is { } source)
                {
                    writer.WriteLine($"({SymbolDisplay.FormatLiteral(parameter.Name, true)}, {source}),");
                }
            }

            writer.Indent--;
            writer.WriteLine("]);");
            writer.Indent--;
            writer.WriteLine("}");
            writer.WriteLineNoTabs(string.Empty);
        }

        var bodies = leaves
            .Where(p => p.Source is BindingSource.Body or BindingSource.QueryOrBody || p.IsForm)
            .Select(p => $"'{p.Name}'")
            .ToList();

        if (bodies.Count > 1 && leaves.Any(p => p.Source == BindingSource.QueryOrBody))
        {
            var message = SymbolDisplay.FormatLiteral(
                $"The request body is read through more than one parameter: {string.Join(", ", bodies)}. "
                + "An endpoint has one body: mark the others with [FromQuery] or [FromHeader], "
                + "and inject services through the endpoint constructor.",
                true);
            WriteBranch(
                writer,
                "if (!options.DisableInferBodyFromParameters)",
                $"throw new InvalidOperationException({message});");
            writer.WriteLineNoTabs(string.Empty);
        }
    }

    public static void WriteBodyTypeInfos(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var bodies = endpoint.Leaves.Where(p => p.Source == BindingSource.Body);

        if (!bodies.Any())
        {
            return;
        }

        foreach (var body in bodies)
        {
            writer.WriteLine($"var bodyTypeInfo{body.Id} = EndpointJson.TypeInfo<{body.Type}>(options);");
        }

        writer.WriteLineNoTabs(string.Empty);
    }

    public static void WriteBindAsyncInfos(IndentedTextWriter writer, EndpointModel endpoint)
    {
        if (!endpoint.Leaves.Any(NeedsInfo))
        {
            return;
        }

        for (var i = 0; i < endpoint.Parameters.Count; i++)
        {
            var parameter = endpoint.Parameters[i];

            if (NeedsInfo(parameter))
            {
                writer.WriteLine($"var info{parameter.Id} = HandleMethod.GetParameters()[{i}];");
            }
            else if (parameter.Members.Any(NeedsInfo))
            {
                MetadataEmitter.WriteMemberInfos(writer, parameter, NeedsInfo);
            }
        }

        writer.WriteLineNoTabs(string.Empty);
    }

    public static void WriteFormRead(IndentedTextWriter writer)
    {
        writer.WriteLine("var files = await RequestForm.ReadFilesAsync(httpContext);");
        WriteBranch(writer, "if (files is null)", "return;");
    }

    public static void Write(IndentedTextWriter writer, ParameterModel parameter)
    {
        var id = parameter.Id;
        var special = parameter.Source switch
        {
            BindingSource.HttpContext => "httpContext",
            BindingSource.HttpRequest => "httpContext.Request",
            BindingSource.HttpResponse => "httpContext.Response",
            BindingSource.User => "httpContext.User",
            BindingSource.CancellationToken => "httpContext.RequestAborted",
            BindingSource.BodyStream => "httpContext.Request.Body",
            BindingSource.BodyPipe => "httpContext.Request.BodyReader",
            _ => null,
        };

        if (special is not null)
        {
            writer.WriteLine($"var p{id} = {special};");
            return;
        }

        if (parameter.Source == BindingSource.BindAsync)
        {
            WriteBindAsync(writer, parameter);
            return;
        }

        if (parameter.Source == BindingSource.Body)
        {
            WriteBody(writer, parameter);
            return;
        }

        if (parameter.IsForm)
        {
            WriteFile(writer, parameter);
            return;
        }

        var key = Key(parameter);

        if (parameter.IsArray)
        {
            WriteArray(writer, parameter, key);
            return;
        }

        if (parameter.Parser == ValueParser.StringValues)
        {
            WriteStringValues(writer, parameter, key);
            return;
        }

        var value = parameter.Source switch
        {
            BindingSource.Route => $"binder.Route({key})",
            BindingSource.Query => $"binder.Query({key})",
            BindingSource.Header => $"binder.Header({key})",
            _ => $"binder.RouteOrQuery({key}, isRoute{id})",
        };

        if (parameter.Parser == ValueParser.String)
        {
            writer.WriteLine(parameter switch
            {
                { DefaultValue: { } fallback } => $"var p{id} = {value}.Value ?? {fallback};",
                { IsOptional: true } => $"var p{id} = {value}.Value;",
                _ => $"var p{id} = {value}.Required();",
            });
            return;
        }

        var nullable = parameter is { IsOptional: true, IsNullableValueType: true };

        writer.WriteLine(
            $"{(nullable ? "var" : LocalType(parameter))} p{id} = {value}."
            + ParseMethod(parameter, nullable, optional: false)
            + "("
            + parameter switch
            {
                { IsOptional: false } => string.Empty,
                { IsNullableValueType: true } or { Parser: ValueParser.Uri } => parameter.DefaultValue ?? "null",
                _ => parameter.DefaultValue ?? $"default({parameter.ParseType})",
            }
            + ");");
    }

    public static void WriteConstruction(IndentedTextWriter writer, ParameterModel parameter)
    {
        var declaration = $"var p{parameter.Id} = new {parameter.Type}";

        if (parameter.Construction == Construction.Constructor)
        {
            writer.WriteLine($"{declaration}({string.Join(", ", parameter.Members.Select(Argument))});");
        }
        else if (parameter.Members.Count == 0)
        {
            writer.WriteLine($"{declaration}();");
        }
        else
        {
            writer.WriteLine(declaration);
            writer.WriteLine("{");
            writer.Indent++;

            foreach (var member in parameter.Members)
            {
                writer.WriteLine($"{Identifier(member.Name)} = {Argument(member)},");
            }

            writer.Indent--;
            writer.WriteLine("};");
        }
    }

    public static string Argument(ParameterModel parameter)
        => parameter switch
        {
            _ when IsNullable(parameter) => parameter.DisallowsNull ? $"p{parameter.Id}!" : $"p{parameter.Id}",
            { IsOptional: true, IsValueType: false } => $"p{parameter.Id}!",
            _ => $"p{parameter.Id}",
        };

    internal static string Identifier(string name)
        => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None && name != "await" ? name : $"@{name}";

    internal static void WriteBranch(IndentedTextWriter writer, string header, params string[] statements)
    {
        if (statements.Length == 1)
        {
            writer.WriteLine($"{header} {statements[0]}");
            return;
        }

        writer.WriteLine(header);
        writer.WriteLine("{");
        writer.Indent++;

        foreach (var statement in statements)
        {
            writer.WriteLine(statement);
        }

        writer.Indent--;
        writer.WriteLine("}");
    }

    private static string LocalType(ParameterModel parameter) => parameter.IsNullableValueType ? parameter.Type : "var";

    private static bool NeedsInfo(ParameterModel parameter) => parameter.Source == BindingSource.BindAsync;

    private static void WriteBindAsync(IndentedTextWriter writer, ParameterModel parameter)
    {
        var id = parameter.Id;
        var call = $"binder.BindAsync<{parameter.Type.TrimEnd('?')}>(info{id})";

        writer.WriteLine(parameter.IsOptional
            ? $"var p{id} = await {call};"
            : $"var p{id} = binder.Required(await {call}, {Key(parameter)});");
    }

    private static void WriteBody(IndentedTextWriter writer, ParameterModel parameter)
    {
        var id = parameter.Id;
        var absent = parameter.IsNullableValueType ? $", default({parameter.Type.TrimEnd('?')})" : string.Empty;
        WriteBranch(
            writer,
            $"if (await RequestBody.ReadAsync(httpContext, bodyTypeInfo{id}{absent}) is not {{ }} b{id})",
            "return;");
        var body = parameter.AllowEmpty ? $"binder.Body(b{id}, allowEmpty: true)" : $"binder.Body(b{id})";

        writer.WriteLine(
            parameter.DefaultValue is { } fallback
                && (parameter.Parser == ValueParser.String || parameter.IsNullableValueType)
                ? $"{parameter.Type} p{id} = {body} ?? {fallback};"
                : $"var p{id} = {body};");
    }

    private static void WriteFile(IndentedTextWriter writer, ParameterModel parameter)
    {
        var id = parameter.Id;

        if (parameter.Source == BindingSource.FormFiles)
        {
            writer.WriteLine($"var p{id} = files;");
            return;
        }

        writer.WriteLine(
            $"var p{id} = binder.File(files, {Key(parameter)})"
            + (parameter.IsOptional ? ".Value;" : ".Required();"));
    }

    private static void WriteArray(IndentedTextWriter writer, ParameterModel parameter, string key)
    {
        var source = parameter.Source == BindingSource.Header ? "Header" : "Query";
        var read = parameter.Parser == ValueParser.String
            ? "Value"
            : ParseMethod(
                parameter,
                parameter.IsElementNullableValueType,
                parameter is { IsElementOptional: true, IsElementNullableValueType: false })
                + "()";

        writer.WriteLine($"var p{parameter.Id} = binder.{source}Array({key}).{read};");
    }

    private static void WriteStringValues(IndentedTextWriter writer, ParameterModel parameter, string key)
    {
        var id = parameter.Id;
        var values = $"binder.{(parameter.Source == BindingSource.Header ? "Header" : "Query")}Values({key})";

        writer.WriteLine(parameter switch
        {
            _ when IsNullable(parameter) && !parameter.HasDefault => $"var p{id} = {values}.ValueOrNull;",
            { IsOptional: false } => $"var p{id} = {values}.Required();",
            _ => $"{LocalType(parameter)} p{id} = {values}.Value;",
        });
    }

    private static string ParseMethod(ParameterModel parameter, bool nullable, bool optional)
        => parameter.Parser switch
        {
            ValueParser.Enum => $"{(nullable ? "ParseNullableEnum" : "ParseEnum")}<{parameter.ParseType}>",
            ValueParser.Uri => optional ? "ParseOptionalUri" : "ParseUri",
            _ => $"{(nullable ? "ParseNullable" : optional ? "ParseOptional" : "Parse")}<{parameter.ParseType}>",
        };

    private static string? TrackedSource(ParameterModel parameter)
        => parameter.Source switch
        {
            BindingSource.Route => "\"Route (Attribute)\"",
            BindingSource.Query => "\"Query (Attribute)\"",
            BindingSource.Header => "\"Header (Attribute)\"",
            BindingSource.RouteOrQuery
                => $"isRoute{parameter.Id} ? \"Route (Inferred)\" : \"Query String (Inferred)\"",
            BindingSource.QueryOrBody => "\"Query String (Inferred)\"",
            BindingSource.Body => "\"Body (Inferred)\"",
            BindingSource.BodyStream or BindingSource.BodyPipe when parameter.IsExplicit => "\"Body (Attribute)\"",
            BindingSource.AsParameters => "\"As Parameter (Attribute)\"",
            _ => null,
        };

    private static bool IsNullable(ParameterModel parameter) => parameter.Type.EndsWith("?", StringComparison.Ordinal);

    internal static string Key(ParameterModel parameter) => SymbolDisplay.FormatLiteral(parameter.RequestName, true);
}
