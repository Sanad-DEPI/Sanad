using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SANAD.API.Swagger;

/// <summary>
/// Declares the 401 and 403 responses that every authorized operation can return, so the published
/// contract matches the runtime authentication and role policy. Anonymous operations are skipped.
/// Business errors (400, 404, 409) stay explicit on each action because each one differs.
/// </summary>
public sealed class AuthorizationResponsesOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!RequiresAuthorization(context))
        {
            return;
        }

        operation.Responses.TryAdd(
            "401",
            new OpenApiResponse { Description = "Missing, expired or invalid access token." });
        operation.Responses.TryAdd(
            "403",
            new OpenApiResponse { Description = "The authenticated user does not hold an allowed role or policy." });
    }

    private static bool RequiresAuthorization(OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var method = context.MethodInfo;
        var controller = method.DeclaringType;

        var allowsAnonymous =
            metadata.OfType<IAllowAnonymous>().Any() ||
            method.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any() ||
            controller?.GetCustomAttributes(inherit: true).OfType<IAllowAnonymous>().Any() == true;

        if (allowsAnonymous)
        {
            return false;
        }

        return metadata.OfType<IAuthorizeData>().Any() ||
               method.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any() ||
               controller?.GetCustomAttributes(inherit: true).OfType<IAuthorizeData>().Any() == true;
    }
}
