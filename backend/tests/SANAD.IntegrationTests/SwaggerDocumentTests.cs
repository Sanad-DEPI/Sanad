using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.Swagger;

namespace SANAD.IntegrationTests;

/// <summary>
/// Builds the OpenAPI document from the running API model. This fails when an endpoint cannot be
/// described (for example a missing response type or an ambiguous route).
/// </summary>
public sealed class SwaggerDocumentTests(SanadWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public void Swagger_Document_Generates_And_Contains_TheApprovedRoutes()
    {
        using var scope = Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();

        var document = provider.GetSwagger("v1");

        Assert.NotEmpty(document.Paths);
        Assert.True(document.Paths.ContainsKey("/api/donations"));
        Assert.True(document.Paths.ContainsKey("/api/donations/{id}/refund"));
        Assert.True(document.Paths.ContainsKey("/api/donations/{id}/refund/resolve"));
        Assert.True(document.Paths.ContainsKey("/api/payouts/{id}/reconcile-closure"));
        Assert.True(document.Paths.ContainsKey("/api/allocations/cases/{caseId}/release"));
        Assert.True(document.Paths.ContainsKey("/api/needs/cases/{caseId}/review"));
    }

    /// <summary>
    /// Every operation must explain its purpose and declare at least one success response. This
    /// keeps the published contract from drifting into undocumented endpoints.
    /// </summary>
    [Fact]
    public void Every_Operation_Has_A_Summary_And_A_Success_Response()
    {
        using var scope = Factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();
        var document = provider.GetSwagger("v1");

        var missing = new List<string>();
        foreach (var path in document.Paths)
        {
            foreach (var operation in path.Value.Operations)
            {
                if (string.IsNullOrWhiteSpace(operation.Value.Summary))
                {
                    missing.Add($"{operation.Key} {path.Key}: no summary");
                }

                if (!operation.Value.Responses.Keys.Any(code => code.StartsWith('2')))
                {
                    missing.Add($"{operation.Key} {path.Key}: no success response");
                }
            }
        }

        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
    }

    /// <summary>
    /// Every authorized operation must declare 401 and 403, and every operation that accepts a
    /// request body must declare 400 (model validation or an explicit business rejection).
    /// </summary>
    [Fact]
    public void Every_Operation_Documents_Its_Error_Responses()
    {
        using var scope = Factory.Services.CreateScope();
        var swagger = scope.ServiceProvider.GetRequiredService<ISwaggerProvider>();
        var apiExplorer = scope.ServiceProvider.GetRequiredService<IApiDescriptionGroupCollectionProvider>();
        var document = swagger.GetSwagger("v1");

        var paths = document.Paths.ToDictionary(
            path => Normalize(path.Key),
            path => path.Value,
            StringComparer.OrdinalIgnoreCase);

        var problems = new List<string>();
        foreach (var api in apiExplorer.ApiDescriptionGroups.Items.SelectMany(group => group.Items))
        {
            if (api.ActionDescriptor is not ControllerActionDescriptor action || api.HttpMethod is null)
            {
                continue;
            }

            var relativePath = "/" + (api.RelativePath ?? string.Empty);
            if (!paths.TryGetValue(Normalize(relativePath), out var item) ||
                !item.Operations.TryGetValue(Parse(api.HttpMethod), out var operation))
            {
                problems.Add($"{api.HttpMethod} {api.RelativePath}: operation missing from the document");
                continue;
            }

            var label = $"{api.HttpMethod} {api.RelativePath}";
            if (RequiresAuthorization(action) && !IsAnonymous(action))
            {
                if (!operation.Responses.ContainsKey("401"))
                {
                    problems.Add($"{label}: no 401 response");
                }

                if (!operation.Responses.ContainsKey("403"))
                {
                    problems.Add($"{label}: no 403 response");
                }
            }

            if (api.ParameterDescriptions.Any(parameter => parameter.Source == BindingSource.Body) &&
                !operation.Responses.ContainsKey("400"))
            {
                problems.Add($"{label}: no 400 response for its request body");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string Normalize(string path) =>
        Regex.Replace(path, @"\{[^}]+\}", "{}").TrimEnd('/');

    private static OperationType Parse(string method) =>
        Enum.Parse<OperationType>(method, ignoreCase: true);

    private static bool RequiresAuthorization(ControllerActionDescriptor action) =>
        action.EndpointMetadata.OfType<IAuthorizeData>().Any() ||
        action.MethodInfo.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any() ||
        action.ControllerTypeInfo.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any();

    private static bool IsAnonymous(ControllerActionDescriptor action) =>
        action.EndpointMetadata.OfType<IAllowAnonymous>().Any() ||
        action.MethodInfo.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any() ||
        action.ControllerTypeInfo.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any();
}
