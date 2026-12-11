using System;
using System.CodeDom.Compiler;
using System.Linq;
using FluentEndpoints.Generators.Models;
using Microsoft.CodeAnalysis.CSharp;

namespace FluentEndpoints.Generators.Emitters;

internal static class MetadataEmitter
{
    public static void Write(IndentedTextWriter writer, EndpointModel endpoint)
    {
        var parameters = endpoint.Parameters;

        writer.WriteLine("var builder = EndpointOptions.Builder(options);");

        if (parameters.Count > 0)
        {
            writer.WriteLine("var parameters = method.GetParameters();");
        }

        foreach (var group in parameters.Where(p => p.Source == BindingSource.AsParameters))
        {
            WriteMemberInfos(writer, group, _ => true);
        }

        if (endpoint.Leaves.Any(p => p.IsValidated))
        {
            writer.WriteLine("builder.Metadata.Add(EndpointMetadata.ValidationProblem());");
        }

        for (var i = 0; i < parameters.Count; i++)
        {
            if (parameters[i].Source == BindingSource.AsParameters)
            {
                foreach (var member in parameters[i].Members)
                {
                    WriteParameter(writer, member, $"info{member.Id}");
                }
            }
            else
            {
                WriteParameter(writer, parameters[i], $"parameters[{i}]");
            }
        }

        if (endpoint.Leaves.FirstOrDefault(p => p.IsForm) is { } form)
        {
            writer.WriteLine($"builder.Metadata.Add(EndpointMetadata.AcceptsFormFiles<{form.ParseType}>());");
            writer.WriteLine("builder.Metadata.Add(EndpointMetadata.RequireAntiforgery);");
        }

        const string disableCookieRedirect = "builder.Metadata.Add(EndpointMetadata.DisableCookieRedirect);";
        var hasBody = endpoint.Leaves.Any(p => p.Source == BindingSource.Body);
        var inferredBody = !hasBody && endpoint.Leaves.Any(p => p.Source == BindingSource.QueryOrBody);

        if (hasBody)
        {
            writer.WriteLine(disableCookieRedirect);
        }
        else if (inferredBody)
        {
            ParameterEmitter.WriteBranch(
                writer,
                "if (!options.DisableInferBodyFromParameters)",
                disableCookieRedirect);
        }

        if (endpoint.Response.Kind == ResponseKind.Text)
        {
            writer.WriteLine(
                "builder.Metadata.Add(new ProducesResponseTypeMetadata(200, typeof(string), [\"text/plain\"]));");
        }
        else if (endpoint.Response.Kind is ResponseKind.Json or ResponseKind.Object)
        {
            writer.WriteLine(
                "builder.Metadata.Add(new ProducesResponseTypeMetadata("
                + $"200, typeof({endpoint.Response.ResultType}), [\"application/json\"]));");

            if (inferredBody)
            {
                ParameterEmitter.WriteBranch(
                    writer,
                    "if (options.DisableInferBodyFromParameters)",
                    disableCookieRedirect);
            }
            else if (!hasBody)
            {
                writer.WriteLine(disableCookieRedirect);
            }
        }

        var providers = parameters
            .Select((p, i) => (Parameter: p, Info: $"parameters[{i}]"))
            .Concat(parameters
                .SelectMany(p => p.Members)
                .Select(m => (Parameter: m, Info: $"info{m.Id}")));

        foreach (var (parameter, info) in providers)
        {
            if (parameter.IsEndpointParameterMetadataProvider)
            {
                writer.WriteLine($"EndpointMetadata.FromParameter<{parameter.ParseType}>({info}, builder);");
            }

            if (parameter.IsEndpointMetadataProvider)
            {
                writer.WriteLine($"EndpointMetadata.FromReturnType<{parameter.ParseType}>(method, builder);");
            }
        }

        if (endpoint.Response.IsEndpointMetadataProvider)
        {
            writer.WriteLine($"EndpointMetadata.FromReturnType<{endpoint.Response.ResultType}>(method, builder);");
        }

        writer.WriteLine("return new() { EndpointMetadata = builder.Metadata.AsReadOnly() };");
    }

    internal static void WriteMemberInfos(
        IndentedTextWriter writer,
        ParameterModel group,
        Func<ParameterModel, bool> include)
    {
        var type = group.ParseType;
        var constructor = group.Construction == Construction.Constructor;

        if (constructor)
        {
            var types = group.Members.Select(m => $"typeof({(m.IsNullableValueType ? m.Type : m.Type.TrimEnd('?'))})");

            writer.WriteLine(
                $"var constructor{group.Id} = "
                + $"typeof({type}).GetConstructor(new[] {{ {string.Join(", ", types)} }})!.GetParameters();");
        }

        for (var i = 0; i < group.Members.Count; i++)
        {
            var member = group.Members[i];

            if (include(member))
            {
                writer.WriteLine(
                    $"var info{member.Id} = new PropertyParameterInfo("
                    + $"typeof({type}).GetProperty(nameof({type}.{ParameterEmitter.Identifier(member.Name)}))!, "
                    + $"{(constructor ? $"constructor{group.Id}[{i}]" : "null")});");
            }
        }
    }

    private static void WriteParameter(IndentedTextWriter writer, ParameterModel parameter, string info)
    {
        if (parameter.Source is BindingSource.Body or BindingSource.QueryOrBody)
        {
            var accepts = "builder.Metadata.Add("
                + $"EndpointMetadata.AcceptsJson<{parameter.Type}>({Literal(parameter.AllowEmpty)}));";

            if (parameter.Source == BindingSource.QueryOrBody)
            {
                ParameterEmitter.WriteBranch(writer, "if (!options.DisableInferBodyFromParameters)", accepts);
            }
            else
            {
                writer.WriteLine(accepts);
            }
        }

        writer.WriteLine(
            "builder.Metadata.Add(new ParameterBindingMetadata("
            + $"{SymbolDisplay.FormatLiteral(parameter.Name, true)}, {info}, hasTryParse: "
            + parameter.Source switch
            {
                BindingSource.RouteOrQuery => "true",
                BindingSource.QueryOrBody => "options.DisableInferBodyFromParameters",
                _ => "false",
            }
            + $", hasBindAsync: {Literal(parameter.Source == BindingSource.BindAsync)}, "
            + $"isOptional: {Literal(parameter.IsOptional)}));");
    }

    private static string Literal(bool value) => value ? "true" : "false";
}
